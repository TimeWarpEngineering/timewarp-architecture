#region Purpose
// Require a browser session and validate the antiforgery token before reading Graph or applying selections.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal sealed partial class DirectoryEndpoints(IHttpContextAccessor httpContextAccessor) : IDirectoryOperations
{
  internal static void Register(IServiceCollection serviceCollection)
  {
    serviceCollection.AddScoped<IDirectoryOperations, DirectoryEndpoints>();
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

  public Task<OneOf<MicrosoftAdministration.DirectoryData, SharedProblemDetails>> ReadAsync(CancellationToken cancellationToken) =>
    ExecuteAsync(null, null, [], cancellationToken);

  public Task<OneOf<MicrosoftAdministration.DirectoryData, SharedProblemDetails>> PreviewAsync(string token, CancellationToken cancellationToken) =>
    ExecuteAsync(token, null, [], cancellationToken);

  public Task<OneOf<MicrosoftAdministration.DirectoryData, SharedProblemDetails>> ApplyAsync(string token, string revision, Guid[] selected, CancellationToken cancellationToken) =>
    ExecuteAsync(token, revision, selected, cancellationToken);

  private async Task<OneOf<MicrosoftAdministration.DirectoryData, SharedProblemDetails>> ExecuteAsync(
    string? token, string? revision, Guid[] selected, CancellationToken cancellationToken)
  {
    HttpContext httpContext = httpContextAccessor.HttpContext!;
    httpContext.Response.Headers.CacheControl = "no-store";
    IServiceProvider serviceProvider = httpContext.RequestServices;
    if (!(await httpContext.AuthenticateAsync(IdentitySessionDefaults.Scheme)).Succeeded ||
        !await serviceProvider.GetRequiredService<CallerPermissionCheck>().HasAsync(PermissionIds.SettingsWrite, cancellationToken))
    {
      return new SharedProblemDetails { Status = 403, Title = "Administrator session required" };
    }

    EntraAuthenticationOptions entraAuthenticationOptions = serviceProvider.GetRequiredService<IOptions<EntraAuthenticationOptions>>().Value;
    IAntiforgery antiforgery = serviceProvider.GetRequiredService<IAntiforgery>();
    DirectorySync.View view;
    List<MicrosoftAdministration.Run> history = [];
    try
    {
      if (!entraAuthenticationOptions.DirectorySyncConfigured || !await EntraSignInOffer.IsOfferedAsync(entraAuthenticationOptions, serviceProvider.GetRequiredService<ISiteSettingsStore>(), cancellationToken))
      {
        return new SharedProblemDetails { Status = 404, Title = "Directory sync unavailable" };
      }

      if (token is not null)
      {
        string header = serviceProvider.GetRequiredService<IOptions<AntiforgeryOptions>>().Value.HeaderName!;
        httpContext.Request.Headers[header] = token;
        if (!await antiforgery.IsRequestValidAsync(httpContext))
          return new SharedProblemDetails { Status = 400, Title = "Refresh the page and try again." };

        CurrentCaller? currentCaller = await serviceProvider.GetRequiredService<ICurrentPrincipalAccessor>().GetCurrentCallerAsync(cancellationToken);
        if (currentCaller is null) return new SharedProblemDetails { Status = 403, Title = "Administrator session required" };
        view = await serviceProvider.GetRequiredService<DirectorySync>().ExecuteAsync(currentCaller.ActorPrincipalId, revision is null ? "preview" : "apply",
          revision, [.. selected], cancellationToken);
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
      return new SharedProblemDetails
      {
        Status = busy ? 409 : 500,
        Title = busy ? "Another directory run is active. Read people again when it finishes."
          : "Directory sync failed. Ask an operator to check storage and the server logs."
      };
    }

    Dictionary<ProfileId, Profile> administrators = [];
    ProfileId[] actors = view.DirectorySnapshot.History.Select(directoryRun => ProfileId.From(directoryRun.ActorPrincipalId.Value)).Distinct().ToArray();
    if (actors.Length > 0)
    {
      try
      {
        IReadOnlyList<Profile> profiles = await serviceProvider.GetRequiredService<IProfileStore>().FindManyAsync(actors, cancellationToken);
        administrators = profiles.ToDictionary(profile => profile.Id);
      }
      catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
      {
        LogHistoryLookupFailure(serviceProvider.GetRequiredService<ILogger<DirectoryEndpoints>>(), exception.GetBaseException().GetType().Name);
      }
    }

    foreach (DirectoryRun directoryRun in view.DirectorySnapshot.History)
    {
      administrators.TryGetValue(ProfileId.From(directoryRun.ActorPrincipalId.Value), out Profile? profile);
      static string[] Ids(PrincipalId[] accounts) => accounts.Select(principalId => principalId.Value.ToString()).ToArray();
      history.Add(new(directoryRun.At, profile?.DisplayName ?? profile?.Email ?? "Unknown administrator",
        directoryRun.ActorPrincipalId.Value.ToString(), Ids(directoryRun.Created), Ids(directoryRun.Updated), Ids(directoryRun.Locked), Ids(directoryRun.Unlocked),
        directoryRun.Skipped, directoryRun.Refused));
    }

    string consent = $"https://entra.microsoft.com/?tenantid={entraAuthenticationOptions.HomeTenantId:D}#view/Microsoft_AAD_RegisteredApps/ApplicationMenuBlade/~/CallAnAPI/appId/{Uri.EscapeDataString(entraAuthenticationOptions.ClientId)}";
    return new MicrosoftAdministration.DirectoryData(antiforgery.GetAndStoreTokens(httpContext).RequestToken!,
      new Uri(consent), view.Notice, view.Revision, view.Rows?.Select(Project).ToArray(), history.ToArray(),
      entraAuthenticationOptions.HomeTenantId is { } home
        ? EntraOrganization.Describe(home, await serviceProvider.GetRequiredService<ISiteSettingsStore>().GetAsync(cancellationToken), entraAuthenticationOptions)
        : null, view.PermissionMissing);
  }

  [LoggerMessage(Level = LogLevel.Warning, Message = "Directory history administrator lookup failed with {FailureType}")]
  private static partial void LogHistoryLookupFailure(ILogger logger, string failureType);

  internal static MicrosoftAdministration.Row Project(DirectoryRow directoryRow)
  {
    DirectoryPerson directoryPerson = directoryRow.DirectoryPerson;
    string details = string.Join(" · ", new[] { directoryPerson.JobTitle, directoryPerson.Department, directoryPerson.OfficeLocation }
      .Where(value => !string.IsNullOrWhiteSpace(value)));
    List<MicrosoftAdministration.Difference> changes = [];
    if (directoryRow.DirectoryChange == DirectoryChange.Changed)
    {
      DirectoryProfile? beforeDirectoryProfile = directoryRow.PreviousDirectoryProfile;
      DirectoryProfile afterDirectoryProfile = directoryRow.For(directoryRow.OwnerPrincipalId!.Value);
      void Difference(string label, string? before, string? after)
      {
        if (before != after) changes.Add(new(label, before, after));
      }

      if (beforeDirectoryProfile is null)
      {
        changes.Add(new("Existing account", Note: "first directory match"));
        (string name, string? email) = DirectoryAccounts.ProfileValues(
          directoryRow.LocalName ?? ProfilePreferenceDefaults.Generate(afterDirectoryProfile.PrincipalId),
          directoryRow.AutomaticName, directoryRow.LocalEmail, null, afterDirectoryProfile);
        if (name != directoryRow.LocalName) Difference("Display name", directoryRow.LocalName, name);
        else if (directoryRow.AutomaticName) changes.Add(new("Directory name", Note: afterDirectoryProfile.DisplayName));
        else changes.Add(new("Directory name", Note: $"{afterDirectoryProfile.DisplayName ?? "—"} · Personal name kept"));
        if (email != directoryRow.LocalEmail) Difference("Email", directoryRow.LocalEmail, email);
        else if (email is not null) changes.Add(new("Directory email", Note: $"{afterDirectoryProfile.Email ?? "—"} · Personal email kept"));
      }
      else
      {
        Difference("Directory name", beforeDirectoryProfile.DisplayName, afterDirectoryProfile.DisplayName);
        Difference("Directory email", beforeDirectoryProfile.Email, afterDirectoryProfile.Email);
      }

      Difference("Job title", beforeDirectoryProfile?.JobTitle, afterDirectoryProfile.JobTitle);
      Difference("Department", beforeDirectoryProfile?.Department, afterDirectoryProfile.Department);
      Difference("Office", beforeDirectoryProfile?.Office, afterDirectoryProfile.Office);
      if (beforeDirectoryProfile is { Included: false }) changes.Add(new("Returning to the directory"));
    }

    return new(directoryPerson.Id, directoryRow.DirectoryChange,
      directoryPerson.DisplayName ?? directoryPerson.UserPrincipalName, directoryPerson.Mail ?? directoryPerson.UserPrincipalName,
      details, changes.ToArray(), directoryRow.Reason, directoryRow.Selected);
  }
}
