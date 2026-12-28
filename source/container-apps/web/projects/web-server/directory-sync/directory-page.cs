#region Purpose
// Serve the session-only directory administrator page and validate every form submission.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal static class DirectoryPage
{
  internal const string Route = "/admin/directory-sync";

  internal static void Register(IServiceCollection serviceCollection)
  {
    serviceCollection.TryAddSingleton<IDirectoryInclusion, LicensedMembers>();
    serviceCollection.AddSingleton<DirectoryMemory>();
    serviceCollection.AddScoped<DirectoryStore>();
    serviceCollection.AddScoped<IDirectoryProfiles>(serviceProvider => serviceProvider.GetRequiredService<DirectoryStore>());
    serviceCollection.AddScoped<DirectoryAccounts>();
    serviceCollection.AddScoped<DirectorySync>();
    serviceCollection.AddSingleton(serviceProvider => new DirectoryReader(
      new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, CheckCertificateRevocationList = true }),
      serviceProvider.GetRequiredService<TimeProvider>()));
    serviceCollection.AddHostedService<DirectorySchedule>();
  }

  internal static bool Configured(EntraAuthenticationOptions entraAuthenticationOptions) =>
    entraAuthenticationOptions.IsWired && entraAuthenticationOptions.HomeTenantId.HasValue && !string.IsNullOrWhiteSpace(entraAuthenticationOptions.ClientSecret);

  internal static void Map(WebApplication webApplication) =>
    webApplication.MapMethods(Route, ["GET", "POST"], (Func<HttpContext, Task<IResult>>)HandleAsync).ExcludeFromDescription();

  private static async Task<IResult> HandleAsync(HttpContext httpContext)
  {
    httpContext.Response.Headers.CacheControl = "no-store";
    CancellationToken cancellationToken = httpContext.RequestAborted;
    IServiceProvider serviceProvider = httpContext.RequestServices;
    if (!(await httpContext.AuthenticateAsync(IdentitySessionDefaults.Scheme)).Succeeded ||
        !await serviceProvider.GetRequiredService<CallerPermissionCheck>().HasAsync(PermissionIds.SettingsWrite, cancellationToken))
    {
      return Results.Forbid();
    }

    EntraAuthenticationOptions entraAuthenticationOptions = serviceProvider.GetRequiredService<IOptions<EntraAuthenticationOptions>>().Value;
    if (!Configured(entraAuthenticationOptions) || !await EntraSignInOffer.IsOfferedAsync(entraAuthenticationOptions, serviceProvider.GetRequiredService<ISiteSettingsStore>(), cancellationToken))
    {
      return Results.NotFound();
    }

    IAntiforgery antiforgery = serviceProvider.GetRequiredService<IAntiforgery>();
    DirectorySync.View view;
    try
    {
      if (HttpMethods.IsPost(httpContext.Request.Method))
      {
        if (!httpContext.Request.HasFormContentType || !await antiforgery.IsRequestValidAsync(httpContext)) return Results.BadRequest();
        IFormCollection formCollection = await httpContext.Request.ReadFormAsync(cancellationToken);
        HashSet<Guid> excluded = [];
        foreach (string? value in formCollection["exclude"])
        {
          if (!Guid.TryParse(value, out Guid key)) return Results.BadRequest();
          excluded.Add(key);
        }

        view = await serviceProvider.GetRequiredService<DirectorySync>().ExecuteAsync(formCollection["action"].ToString(),
          formCollection["revision"].ToString(), excluded, cancellationToken);
      }
      else
      {
        view = new(await serviceProvider.GetRequiredService<DirectoryStore>().ReadAsync(cancellationToken));
      }
    }
    catch (Exception) when (!cancellationToken.IsCancellationRequested)
    {
      return Results.Text("Directory sync could not finish. Check for an active run or a storage error, then reload.", statusCode: 409);
    }

    return Results.Content(Render(view, antiforgery.GetAndStoreTokens(httpContext).RequestToken!, entraAuthenticationOptions), "text/html; charset=utf-8");
  }

  internal static string Render(DirectorySync.View view, string token, EntraAuthenticationOptions entraAuthenticationOptions)
  {
    static string Encode(string? value) => WebUtility.HtmlEncode(value ?? "");
    DirectorySnapshot directorySnapshot = view.DirectorySnapshot;
    (string title, string message) = directorySnapshot.DirectoryPhase switch
    {
      DirectoryPhase.Off => ("Off", "People who leave are no longer locked automatically. Preview your home organization to begin."),
      DirectoryPhase.Waiting => ("Waiting for permission", "Add Microsoft Graph User.Read.All as an application permission and grant administrator consent."),
      DirectoryPhase.Ready => ("Ready for confirmation", "Review everyone below before confirming. No accounts change during preview."),
      DirectoryPhase.On => ("On", string.Create(CultureInfo.InvariantCulture, $"Runs hourly. Next run at {directorySnapshot.Next:yyyy-MM-ddTHH:mm:sszzz}.")),
      DirectoryPhase.PermissionLost => ("Permission withdrawn", "Runs have stopped. Restore User.Read.All administrator consent and preview again."),
      DirectoryPhase.SecretExpired => ("Check the credential", "Runs have stopped. Renew the sign-in secret and preview again."),
      DirectoryPhase.Brake => ("Locks paused", $"This run would lock {directorySnapshot.Pending.Length} accounts. No accounts were locked. Review the list before approving."),
      _ => throw new InvalidOperationException()
    };
    StringBuilder stringBuilder = new();
    if (directorySnapshot.DirectoryPhase is DirectoryPhase.Waiting or DirectoryPhase.PermissionLost or DirectoryPhase.Off)
    {
      stringBuilder.Append(CultureInfo.InvariantCulture, $"""
        <p><a href="https://portal.azure.com/{entraAuthenticationOptions.HomeTenantId:D}/#view/Microsoft_AAD_RegisteredApps/ApplicationMenuBlade/~/CallAnAPI/appId/{Uri.EscapeDataString(entraAuthenticationOptions.ClientId)}">Review administrator consent</a></p>
        """);
    }

    if (directorySnapshot.DirectoryPhase == DirectoryPhase.Brake)
    {
      foreach (PrincipalId principalId in directorySnapshot.Pending)
        stringBuilder.Append(CultureInfo.InvariantCulture, $"<p>{Encode(directorySnapshot.Profiles.Values.First(directoryProfile => directoryProfile.PrincipalId == principalId).DisplayName)} · {principalId}</p>");
      stringBuilder.Append("<button name=action value=approve>Confirm locks</button>");
    }

    if (view.Rows is { } rows)
    {
      stringBuilder.Append("<h2>Preview</h2><p>Free licences count. Tick Leave out to exclude someone from every run. Clear it to include them again. Previously synced people who leave the selection will be locked.</p>");
      foreach (DirectoryRow directoryRow in rows)
      {
        DirectoryPerson directoryPerson = directoryRow.DirectoryPerson;
        string check = directorySnapshot.Excluded.Contains(directoryPerson.Id) ? "checked" : "";
        string choice = directoryRow.Reason is null ? $"<label><input type=checkbox name=exclude value='{directoryPerson.Id}' {check}> Leave out</label>" : "";
        string decision = directoryRow.Reason is null ? directoryRow.Decision : $"Skip · {directoryRow.Reason}";
        stringBuilder.Append(CultureInfo.InvariantCulture, $"<article><div><strong>{Encode(directoryPerson.DisplayName)}</strong><br>{Encode(directoryPerson.Mail ?? directoryPerson.UserPrincipalName)}</div><span>{Encode(decision)}</span>{choice}</article>");
      }

      stringBuilder.Append("<button name=action value=confirm>Confirm and sync</button>");
    }
    else
    {
      if (directorySnapshot.DirectoryPhase == DirectoryPhase.On) stringBuilder.Append("<button name=action value=now>Sync now</button>");
      stringBuilder.Append("<button name=action value=preview>Preview directory</button>");
    }

    if (directorySnapshot.DirectoryPhase != DirectoryPhase.Off)
    {
      stringBuilder.Append("<button class=secondary name=action value=off>Turn off</button><p>Turning off keeps all data and stops automatic locks when people leave.</p>");
    }

    stringBuilder.Append("<h2>Run history</h2>");
    if (directorySnapshot.History.Count == 0) stringBuilder.Append("<p>No runs yet.</p>");
    foreach (DirectoryRun directoryRun in directorySnapshot.History)
      stringBuilder.Append(CultureInfo.InvariantCulture, $"<article><div><strong>{Encode(directoryRun.Outcome)}</strong><br>{directoryRun.At:yyyy-MM-ddTHH:mm:sszzz}</div><span>{directoryRun.Created} created · {directoryRun.Matched} matched · {directoryRun.Skipped} skipped<br>{directoryRun.Locked} locked · {directoryRun.Unlocked} unlocked · {directoryRun.Refused} refused</span></article>");
    return $$"""
      <!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
      <title>Directory sync · Administration</title><style>
      :root{color-scheme:light dark;--ink:light-dark(#193042,#e4edf7);--accent:light-dark(#00685f,#71e2cc);--line:light-dark(#cbd9e1,#41505e)}
      body{margin:0;background:light-dark(#f4f7fa,#101821);color:var(--ink);font:1rem/1.55 system-ui,sans-serif}
      main{max-width:52rem;margin:auto;padding:clamp(1rem,5vw,4rem);overflow-wrap:anywhere}
      a,h2{color:var(--accent)}h1{line-height:1.15;font-size:clamp(2rem,5vw,3rem);margin:.65em 0}h2{font-size:1.25rem;margin:1.4rem 0 .4rem}
      form{padding:clamp(1rem,4vw,2rem);background:light-dark(white,#192431);border:1px solid var(--line);border-radius:1rem}
      form>h2:first-child{margin-top:0}article{display:flex;align-items:center;flex-wrap:wrap;gap:.6rem 1rem;padding:1rem 0;border-top:1px solid var(--line)}
      article div{flex:1 1 14rem;min-width:0}label{cursor:pointer}button{font:inherit;font-weight:600;cursor:pointer;padding:.6rem 1rem;border:1px solid var(--accent);border-radius:.45rem;background:var(--accent);color:light-dark(white,#10231f);margin:.8rem .55rem 0 0}
      .secondary{background:transparent;color:var(--accent)}button:hover{text-decoration:underline}input{accent-color:var(--accent)}
      </style></head><body><main><a href="/Admin/Authentication">← Authentication</a><h1>Directory sync</h1>
      <p>Microsoft 365 · Home organization only</p><form method="post" action="{{Route}}"><h2>{{title}}</h2><p>{{Encode(message)}}</p>
      <strong role="status">{{Encode(view.Notice)}}</strong><input type="hidden" name="__RequestVerificationToken" value="{{Encode(token)}}">
      <input type="hidden" name="revision" value="{{Encode(directorySnapshot.Revision)}}">{{stringBuilder}}</form></main></body></html>
      """;
  }
}
