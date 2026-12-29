#region Purpose
// Serve the session-only directory administrator page and validate every form submission.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal static class DirectoryEndpoints
{
  internal const string Route = MicrosoftAdministration.DirectoryPath;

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
    List<MicrosoftAdministration.Run> history = [];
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

      foreach (DirectoryRun directoryRun in view.DirectorySnapshot.History)
      {
        Profile? profile = await serviceProvider.GetRequiredService<IProfileStore>()
          .FindAsync(ProfileId.From(directoryRun.ActorPrincipalId.Value), cancellationToken);
        static string[] Ids(PrincipalId[] accounts) => accounts.Select(principalId => principalId.Value.ToString()).ToArray();
        history.Add(new(directoryRun.At, profile?.DisplayName ?? profile?.Email ?? "Unknown administrator",
          directoryRun.ActorPrincipalId.Value.ToString(), Ids(directoryRun.Created), Ids(directoryRun.Updated), Ids(directoryRun.Locked), Ids(directoryRun.Unlocked),
          directoryRun.Skipped, directoryRun.Refused));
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

    string consent = $"https://portal.azure.com/{entraAuthenticationOptions.HomeTenantId:D}/#view/Microsoft_AAD_RegisteredApps/ApplicationMenuBlade/~/CallAnAPI/appId/{Uri.EscapeDataString(entraAuthenticationOptions.ClientId)}";
    return Results.Json(new MicrosoftAdministration.DirectoryData(antiforgery.GetAndStoreTokens(httpContext).RequestToken!,
      new Uri(consent), view.Notice, view.Revision, view.Failed, view.Rows?.Select(Project).ToArray(), history.ToArray()), statusCode: status);
  }

  internal static MicrosoftAdministration.Row Project(DirectoryRow directoryRow)
  {
    DirectoryPerson directoryPerson = directoryRow.DirectoryPerson;
    string details = string.Join(" · ", new[] { directoryPerson.JobTitle, directoryPerson.Department, directoryPerson.OfficeLocation }
      .Where(value => !string.IsNullOrWhiteSpace(value)));
    string changes = "";
    if (directoryRow.DirectoryChange == DirectoryChange.Changed)
    {
      DirectoryProfile? beforeDirectoryProfile = directoryRow.PreviousDirectoryProfile;
      DirectoryProfile afterDirectoryProfile = directoryRow.For(directoryRow.OwnerPrincipalId!.Value);
      void Difference(string label, string? before, string? after)
      {
        if (before != after) changes += $"\n{label} · {(before ?? "—")} → {(after ?? "—")}";
      }

      if (beforeDirectoryProfile is null)
      {
        changes = "\nExisting account · first directory match";
        (string name, string? email) = DirectoryAccounts.ProfileValues(
          directoryRow.LocalName ?? ProfilePreferenceDefaults.DisplayName, directoryRow.LocalEmail, null, afterDirectoryProfile);
        if (name != directoryRow.LocalName) Difference("Display name", directoryRow.LocalName, name);
        else changes += $"\nDirectory name · {(afterDirectoryProfile.DisplayName ?? "—")} · Personal name kept";
        if (email != directoryRow.LocalEmail) Difference("Email", directoryRow.LocalEmail, email);
        else if (email is not null) changes += $"\nDirectory email · {(afterDirectoryProfile.Email ?? "—")} · Personal email kept";
      }
      else
      {
        Difference("Directory name", beforeDirectoryProfile.DisplayName, afterDirectoryProfile.DisplayName);
        Difference("Directory email", beforeDirectoryProfile.Email, afterDirectoryProfile.Email);
      }

      Difference("Job title", beforeDirectoryProfile?.JobTitle, afterDirectoryProfile.JobTitle);
      Difference("Department", beforeDirectoryProfile?.Department, afterDirectoryProfile.Department);
      Difference("Office", beforeDirectoryProfile?.Office, afterDirectoryProfile.Office);
      if (beforeDirectoryProfile is { Included: false }) changes += "\nReturning to the directory";
    }

    return new(directoryPerson.Id, directoryRow.DirectoryChange.ToString(),
      directoryPerson.DisplayName ?? directoryPerson.UserPrincipalName, directoryPerson.Mail ?? directoryPerson.UserPrincipalName,
      details, changes.TrimStart(), directoryRow.Reason, directoryRow.Selected);
  }
}
