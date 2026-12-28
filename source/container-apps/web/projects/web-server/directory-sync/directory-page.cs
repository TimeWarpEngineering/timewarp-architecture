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
    serviceCollection.AddMemoryCache();
  }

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
    IAntiforgery antiforgery = serviceProvider.GetRequiredService<IAntiforgery>();
    DirectorySync.View view;
    int status = StatusCodes.Status200OK;
    try
    {
      if (!entraAuthenticationOptions.DirectorySyncConfigured || !await EntraSignInOffer.IsOfferedAsync(entraAuthenticationOptions, serviceProvider.GetRequiredService<ISiteSettingsStore>(), cancellationToken))
      {
        return Results.NotFound();
      }

      if (HttpMethods.IsPost(httpContext.Request.Method))
      {
        httpContext.Features.Set<Microsoft.AspNetCore.Http.Features.IFormFeature>(
          new Microsoft.AspNetCore.Http.Features.FormFeature(httpContext.Request, new Microsoft.AspNetCore.Http.Features.FormOptions { ValueCountLimit = 100000 }));
        if (!httpContext.Request.HasFormContentType || !await antiforgery.IsRequestValidAsync(httpContext)) return Results.BadRequest();
        IFormCollection formCollection = await httpContext.Request.ReadFormAsync(cancellationToken);
        HashSet<Guid> selected = [];
        foreach (string? value in formCollection["selected"])
        {
          if (!Guid.TryParse(value, out Guid key)) return Results.BadRequest();
          selected.Add(key);
        }

        CurrentCaller? currentCaller = await serviceProvider.GetRequiredService<ICurrentPrincipalAccessor>().GetCurrentCallerAsync(cancellationToken);
        if (currentCaller is null) return Results.Forbid();
        view = await serviceProvider.GetRequiredService<DirectorySync>().ExecuteAsync(currentCaller.ActorPrincipalId, formCollection["action"].ToString(),
          formCollection["revision"].ToString(), selected, cancellationToken);
      }
      else
      {
        view = new(await serviceProvider.GetRequiredService<DirectoryStore>().ReadAsync(cancellationToken));
      }
    }
    catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
    {
      DirectorySync.LogFailure(serviceProvider.GetRequiredService<ILogger<DirectorySync>>(), exception);
      bool busy = exception is DirectoryBusyException;
      status = busy ? StatusCodes.Status409Conflict : StatusCodes.Status500InternalServerError;
      view = new(new(), Notice: busy
        ? "Another directory run is active. Read people again when it finishes."
        : "Directory sync failed. Ask an operator to check storage and the server logs.", Failed: true);
    }

    return Results.Content(Render(view, antiforgery.GetAndStoreTokens(httpContext).RequestToken!, entraAuthenticationOptions), "text/html; charset=utf-8", statusCode: status);
  }

  internal static string Render(DirectorySync.View view, string token, EntraAuthenticationOptions entraAuthenticationOptions)
  {
    static string Encode(string? value) => WebUtility.HtmlEncode(value ?? "");
    DirectorySnapshot directorySnapshot = view.DirectorySnapshot;
    StringBuilder stringBuilder = new();
    stringBuilder.Append(CultureInfo.InvariantCulture, $"""
      <p><a href="https://portal.azure.com/{entraAuthenticationOptions.HomeTenantId:D}/#view/Microsoft_AAD_RegisteredApps/ApplicationMenuBlade/~/CallAnAPI/appId/{Uri.EscapeDataString(entraAuthenticationOptions.ClientId)}">Review administrator consent</a></p>
      """);
    if (view.Rows is { } rows)
    {
      stringBuilder.Append("<h2>Preview</h2><p>Only ticked changes will be applied. Free licences count. Unticked new accounts and locks stay unticked after Apply.</p>");
      foreach (IGrouping<DirectoryChange, DirectoryRow> group in rows.GroupBy(directoryRow => directoryRow.DirectoryChange).OrderBy(group => group.Key))
      {
        string heading = group.Key switch
        {
          DirectoryChange.Lock => "To be locked",
          DirectoryChange.Unlock => "To be unlocked",
          _ => group.Key.ToString()
        };
        stringBuilder.Append(CultureInfo.InvariantCulture, $"<h2>{heading} · {group.Count()}</h2>");
        if (group.Key == DirectoryChange.Lock)
          stringBuilder.Append("<p>Recent changes can take time to appear in Microsoft 365. Check missing people before locking them.</p>");
        foreach (DirectoryRow directoryRow in group)
        {
          DirectoryPerson directoryPerson = directoryRow.DirectoryPerson;
          string check = directoryRow.Selected ? "checked" : "";
          string choice = group.Key == DirectoryChange.Skipped ? "" : $"<input type=checkbox name=selected value='{directoryPerson.Id}' {check}>";
          string details = string.Join(" · ", new[] { directoryPerson.JobTitle, directoryPerson.Department, directoryPerson.OfficeLocation }
            .Where(value => !string.IsNullOrWhiteSpace(value)));
          string changes = "";
          if (group.Key == DirectoryChange.Changed)
          {
            DirectoryProfile? beforeDirectoryProfile = directoryRow.PreviousDirectoryProfile;
            DirectoryProfile afterDirectoryProfile = directoryRow.For(directoryRow.OwnerPrincipalId!.Value);
            void Difference(string label, string? before, string? after)
            {
              if (before != after) changes += $"<br>{label} · {Encode(before ?? "—")} → {Encode(after ?? "—")}";
            }

            if (beforeDirectoryProfile is null)
            {
              changes = "<br>Existing account · first directory match";
              (string name, string? email) = DirectoryAccounts.ProfileValues(
                directoryRow.LocalName ?? ProfilePreferenceDefaults.DisplayName, directoryRow.LocalEmail, null, afterDirectoryProfile);
              if (name != directoryRow.LocalName) Difference("Display name", directoryRow.LocalName, name);
              else changes += $"<br>Directory name · {Encode(afterDirectoryProfile.DisplayName ?? "—")} · Personal name kept";
              if (email != directoryRow.LocalEmail) Difference("Email", directoryRow.LocalEmail, email);
              else if (email is not null) changes += $"<br>Directory email · {Encode(afterDirectoryProfile.Email ?? "—")} · Personal email kept";
            }
            else
            {
              Difference("Directory name", beforeDirectoryProfile.DisplayName, afterDirectoryProfile.DisplayName);
              Difference("Directory email", beforeDirectoryProfile.Email, afterDirectoryProfile.Email);
            }

            Difference("Job title", beforeDirectoryProfile?.JobTitle, afterDirectoryProfile.JobTitle);
            Difference("Department", beforeDirectoryProfile?.Department, afterDirectoryProfile.Department);
            Difference("Office", beforeDirectoryProfile?.Office, afterDirectoryProfile.Office);
            if (beforeDirectoryProfile is { Included: false }) changes += "<br>Returning to the directory";
          }

          stringBuilder.Append(CultureInfo.InvariantCulture, $"<article><label>{choice}<strong>{Encode(directoryPerson.DisplayName ?? directoryPerson.UserPrincipalName)}</strong><br>{Encode(directoryPerson.Mail ?? directoryPerson.UserPrincipalName)}<br>{Encode(details)}{changes}</label><span>{Encode(directoryRow.Reason)}</span></article>");
        }
      }

      stringBuilder.Append("<button name=action value=apply>Apply</button>");
    }

    stringBuilder.Append("<button name=action value=preview>Read people</button><h2>Run history</h2>");
    if (view.Failed) stringBuilder.Append("<p>History unavailable.</p>");
    else if (directorySnapshot.History.Count == 0) stringBuilder.Append("<p>No runs yet.</p>");
    foreach (DirectoryRun directoryRun in directorySnapshot.History)
    {
      stringBuilder.Append(CultureInfo.InvariantCulture, $"<article><div><strong>{directoryRun.At:yyyy-MM-ddTHH:mm:sszzz}</strong><br>By {directoryRun.ActorPrincipalId}</div><span>{directoryRun.Created.Length} created · {directoryRun.Updated.Length} updated · {directoryRun.Skipped} skipped<br>{directoryRun.Locked.Length} locked · {directoryRun.Unlocked.Length} unlocked · {directoryRun.Refused} refused</span></article>");
      stringBuilder.Append("<details><summary>Account IDs</summary>");
      foreach ((string label, PrincipalId[] accounts) in new[] { ("Created", directoryRun.Created), ("Updated", directoryRun.Updated), ("Locked", directoryRun.Locked), ("Unlocked", directoryRun.Unlocked) })
      {
        foreach (PrincipalId principalId in accounts)
          stringBuilder.Append(CultureInfo.InvariantCulture, $"<p>{label} · {principalId}</p>");
      }

      stringBuilder.Append("</details>");
    }

    return $$"""
      <!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
      <title>Directory sync · Administration</title><style>
      :root{color-scheme:light dark;--ink:light-dark(#193042,#e4edf7);--accent:light-dark(#00685f,#71e2cc);--line:light-dark(#cbd9e1,#41505e)}
      body{margin:0;background:light-dark(#f4f7fa,#101821);color:var(--ink);font:1rem/1.55 system-ui,sans-serif}
      main{max-width:52rem;margin:auto;padding:clamp(1rem,5vw,4rem);overflow-wrap:anywhere}
      a,h2{color:var(--accent)}h1{line-height:1.15;font-size:clamp(2rem,5vw,3rem);margin:.65em 0}h2{font-size:1.25rem;margin:1.4rem 0 .4rem}
      form{padding:clamp(1rem,4vw,2rem);background:light-dark(white,#192431);border:1px solid var(--line);border-radius:1rem}
      form>h2:first-child{margin-top:0}article{display:flex;align-items:center;flex-wrap:wrap;gap:.6rem 1rem;padding:1rem 0;border-top:1px solid var(--line)}
      article div,article label{flex:1 1 14rem;min-width:0}label{cursor:pointer}button{font:inherit;font-weight:600;cursor:pointer;padding:.6rem 1rem;border:1px solid var(--accent);border-radius:.45rem;background:var(--accent);color:light-dark(white,#10231f);margin:.8rem .55rem 0 0}
      .secondary{background:transparent;color:var(--accent)}button:hover{text-decoration:underline}input{width:1.1rem;height:1.1rem;margin:0 .6rem 0 0;accent-color:var(--accent)}
      </style></head><body><main><a href="/Admin/Authentication">← Authentication</a><h1>Directory sync</h1>
      <p>Microsoft 365 · Home organization only</p>
      <p>Nothing runs automatically. People who leave keep access until you lock their accounts or apply a directory sync.</p>
      <form method="post" action="{{Route}}">
      <strong role="status">{{Encode(view.Notice)}}</strong><input type="hidden" name="__RequestVerificationToken" value="{{Encode(token)}}">
      <input type="hidden" name="revision" value="{{Encode(view.Revision)}}">{{stringBuilder}}</form></main></body></html>
      """;
  }
}
