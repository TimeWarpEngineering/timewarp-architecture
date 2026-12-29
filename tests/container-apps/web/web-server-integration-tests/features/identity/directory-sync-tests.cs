#region Purpose
// Drive the real directory workflow with fake paged HTTP responses and both identity stores.
#endregion

namespace DirectorySyncTests;

internal class DirectorySync_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<DirectorySync_Given_>();

  private sealed class Graph : HttpMessageHandler
  {
    internal Guid[] Keys { get; } = Enumerable.Range(0, 9).Select(_ => Guid.NewGuid()).ToArray();
    internal TaskCompletionSource? BothReadingTaskCompletionSource { get; set; }
    private int Waiting;
    internal int Count { get; set; } = 9;
    internal bool Denied { get; set; }
    internal bool Expired { get; set; }
    internal bool FailSecond { get; set; }
    internal int Retries { get; private set; }
    internal string? UserType { get; set; } = "Member";
    internal string Name { get; set; } = "Mira Lane";

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage httpRequestMessage, CancellationToken cancellationToken)
    {
      static Task<HttpResponseMessage> Reply(HttpStatusCode httpStatusCode, object data) =>
        Task.FromResult(new HttpResponseMessage(httpStatusCode) { Content = System.Net.Http.Json.JsonContent.Create(data) });
      if (httpRequestMessage.Method == HttpMethod.Post)
        return Reply(Expired ? HttpStatusCode.Unauthorized : HttpStatusCode.OK, new { access_token = "fake" });

      httpRequestMessage.Headers.Authorization!.Parameter.ShouldBe("fake");
      if (Denied) return Reply(HttpStatusCode.Forbidden, new { });
      if (Retries++ == 0)
      {
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests)
        {
          Headers = { RetryAfter = new RetryConditionHeaderValue(TimeSpan.Zero) }
        });
      }

      bool second = httpRequestMessage.RequestUri!.Query == "?page=2";
      if (second && FailSecond) return Reply(HttpStatusCode.BadGateway, new { });
      if (!second) httpRequestMessage.RequestUri.Query.ShouldContain("$top=999");
      Dictionary<string, object> page = new()
      {
        ["value"] = Keys.Take(Count).Where((_, index) => (index >= 4) == second).Select(key => new
        {
          id = key, displayName = Name, mail = "mira@example.test", userPrincipalName = "mira@example.test",
          jobTitle = "Engineer", department = "Design", officeLocation = "East", accountEnabled = true,
          assignedLicenses = new[] { new { } }, userType = UserType
        }).ToArray()
      };
      if (!second) page["@odata.nextLink"] = "https://graph.microsoft.com/v1.0/users?page=2";
      if (second && BothReadingTaskCompletionSource is not null) return WaitForBothAsync(page);
      return Reply(HttpStatusCode.OK, page);
    }

    private async Task<HttpResponseMessage> WaitForBothAsync(Dictionary<string, object> page)
    {
      if (Interlocked.Increment(ref Waiting) == 2) BothReadingTaskCompletionSource!.TrySetResult();
      await BothReadingTaskCompletionSource!.Task.WaitAsync(TimeSpan.FromSeconds(30));
      return new HttpResponseMessage(HttpStatusCode.OK) { Content = System.Net.Http.Json.JsonContent.Create(page) };
    }
  }

  private sealed class Scenario : IDisposable
  {
    internal Graph Graph { get; } = new() { Count = 1 };
    internal InMemoryPrincipalStore InMemoryPrincipalStore { get; } = new();
    internal InMemoryProfileStore InMemoryProfileStore { get; } = new();
    internal InMemoryPrincipalRoleStore InMemoryPrincipalRoleStore { get; }
    internal InMemoryAccountLockStore InMemoryAccountLockStore { get; }
    internal InMemorySiteSettingsStore InMemorySiteSettingsStore { get; } = new();
    internal IOptions<EntraAuthenticationOptions> Options { get; } = Microsoft.Extensions.Options.Options.Create(
      new EntraAuthenticationOptions { ClientId = "app", TenantId = Guid.NewGuid().ToString(), ClientSecret = "synthetic" });
    internal DirectoryStore DirectoryStore { get; }
    internal DirectorySync DirectorySync { get; }
    internal PrincipalId ActorPrincipalId { get; } = PrincipalId.New();
    private readonly HttpClient HttpClient;
    private readonly MemoryMergeBoundary MemoryMergeBoundary = new();
    private readonly DirectoryMemory DirectoryMemory = new();
    private readonly ServiceProvider ServiceProvider = new ServiceCollection().BuildServiceProvider();
    private readonly Microsoft.Extensions.Caching.Memory.MemoryCache MemoryCache = new(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());

    internal Scenario()
    {
      HttpClient = new(Graph);
      InMemoryPrincipalRoleStore = new(MemoryMergeBoundary);
      InMemoryAccountLockStore = new(MemoryMergeBoundary);
      EffectiveRolesResolver effectiveRolesResolver = new(InMemoryPrincipalRoleStore, Microsoft.Extensions.Options.Options.Create(
        new BootstrapAdministratorOptions { BootstrapAdministratorPrincipalIds = [] }), InMemoryPrincipalStore);
      AccountLockService accountLockService = new(InMemoryAccountLockStore, InMemoryPrincipalStore, effectiveRolesResolver,
        new InMemoryRolePermissionStore(new InMemoryRoleStore()), System.TimeProvider.System);
      DirectoryStore = new(DirectoryMemory, InMemoryPrincipalStore, ServiceProvider, Options);
      DirectoryAccounts directoryAccounts = new(InMemoryPrincipalStore, InMemoryProfileStore, accountLockService,
        InMemoryAccountLockStore, new LicensedMembers(), Options);
      DirectorySync = new(DirectoryStore, directoryAccounts, new DirectoryReader(HttpClient, System.TimeProvider.System),
        Options, InMemorySiteSettingsStore, System.TimeProvider.System, MemoryCache, NullLogger<DirectorySync>.Instance);
    }

    internal Task EnableAsync() => InMemorySiteSettingsStore.AddAsync(SiteSettings.Create(true, false, PasskeyPromptMode.Soft));

    internal Task<DirectorySync.View> PreviewAsync(PrincipalId? otherPrincipalId = null) =>
      DirectorySync.ExecuteAsync(otherPrincipalId ?? ActorPrincipalId, "preview", null, [], CancellationToken.None);

    internal Task<DirectorySync.View> ApplyAsync(DirectorySync.View view, PrincipalId? otherPrincipalId = null) =>
      DirectorySync.ExecuteAsync(otherPrincipalId ?? ActorPrincipalId, "apply", view.Revision,
        view.Rows!.Where(directoryRow => directoryRow.Selected).Select(directoryRow => directoryRow.DirectoryPerson.Id).ToHashSet(), CancellationToken.None);

    internal async Task<PrincipalId> AddExistingAsync(Guid key)
    {
      var existingPrincipal = Principal.Create(PrincipalKind.Human);
      await InMemoryPrincipalStore.AddPrincipalAsync(existingPrincipal);
      Guid tenant = Options.Value.HomeTenantId!.Value;
      await InMemoryPrincipalStore.AddCredentialAsync(Credential.Create(existingPrincipal.Id, CredentialType.EntraAccount,
        EntraAccountHandle.Encode(tenant, key), EntraIssuerMaterial.FromTenantId(tenant), EntraIdTokenClaims.ProviderLabel));
      return existingPrincipal.Id;
    }

    internal async Task<PrincipalId> CreateAsync()
    {
      await EnableAsync();
      return (await ApplyAsync(await PreviewAsync())).DirectorySnapshot.History.Single().Created.Single();
    }

    public void Dispose()
    {
      HttpClient.Dispose();
      MemoryMergeBoundary.Dispose();
      DirectoryMemory.Dispose();
      ServiceProvider.Dispose();
      MemoryCache.Dispose();
    }
  }

  public static async Task Reject_Incomplete_Pages_Missing_Consent_And_Expired_Credentials()
  {
    using Scenario scenario = new();
    await scenario.EnableAsync();
    scenario.Graph.Denied = true;
    (await scenario.PreviewAsync()).Notice!.ShouldContain("User.Read.All");
    scenario.Graph.Denied = false;
    scenario.Graph.FailSecond = true;
    (await scenario.PreviewAsync()).Rows.ShouldBeNull();
    scenario.Graph.Expired = true;
    (await scenario.PreviewAsync()).Notice!.ShouldContain("credential");
  }

  public static async Task Include_Unclassified_Licensed_Members()
  {
    using Scenario scenario = new();
    await scenario.EnableAsync();
    scenario.Graph.UserType = null;
    (await scenario.PreviewAsync()).Rows!.Single().DirectoryChange.ShouldBe(DirectoryChange.New);
  }

  public static async Task Page_Retry_Match_Existing_And_Remember_Unticked_People()
  {
    using Scenario scenario = new();
    await scenario.EnableAsync();
    scenario.Graph.Count = 9;
    PrincipalId existingPrincipalId = await scenario.AddExistingAsync(scenario.Graph.Keys[7]);
    DirectorySync.View previewView = await scenario.PreviewAsync();
    previewView.Rows!.SelectMany(directoryRow => DirectoryEndpoints.Project(directoryRow).Changes).ShouldContain(difference => difference.Label == "Existing account");
    previewView.Rows!.Count.ShouldBe(9);
    scenario.Graph.Retries.ShouldBe(3);
    previewView.DirectorySnapshot.Profiles.ShouldBeEmpty();
    DirectorySnapshot firstDirectorySnapshot = (await scenario.DirectorySync.ExecuteAsync(scenario.ActorPrincipalId, "apply", previewView.Revision,
      scenario.Graph.Keys.Take(8).ToHashSet(), CancellationToken.None)).DirectorySnapshot;
    firstDirectorySnapshot.History[0].Created.Length.ShouldBe(7);
    firstDirectorySnapshot.History[0].Updated.Single().ShouldBe(existingPrincipalId);
    firstDirectorySnapshot.History[0].ActorPrincipalId.ShouldBe(scenario.ActorPrincipalId);
    firstDirectorySnapshot.Profiles.ContainsKey(scenario.Graph.Keys[8]).ShouldBeFalse();
    (await scenario.PreviewAsync()).Rows!.Single(directoryRow => directoryRow.DirectoryPerson.Id == scenario.Graph.Keys[8]).Selected.ShouldBeFalse();
  }

  public static async Task First_Match_Shows_And_Keeps_Personal_Name_And_Email()
  {
    using Scenario scenario = new();
    await scenario.EnableAsync();
    PrincipalId principalId = await scenario.AddExistingAsync(scenario.Graph.Keys[0]);
    var profileId = ProfileId.From(principalId.Value);
    Profile profile = Profile.Create(profileId, "My choice", "en-US", "US", "dark");
    profile.SetEmail("chosen@example.test");
    await scenario.InMemoryProfileStore.AddAsync(profile);

    DirectorySync.View previewView = await scenario.PreviewAsync();
    MicrosoftAdministration.Difference[] differences = previewView.Rows!.SelectMany(directoryRow => DirectoryEndpoints.Project(directoryRow).Changes).ToArray();
    differences.ShouldContain(difference => difference.Label == "Directory name" && difference.Note == "Mira Lane · Personal name kept");
    differences.ShouldContain(difference => difference.Label == "Directory email" && difference.Note == "mira@example.test · Personal email kept");
    differences.ShouldNotContain(difference => difference.Before == "My choice");
    differences.ShouldNotContain(difference => difference.Before == "chosen@example.test");

    DirectorySnapshot directorySnapshot = (await scenario.ApplyAsync(previewView)).DirectorySnapshot;
    directorySnapshot.History.Single().Updated.Single().ShouldBe(principalId);
    directorySnapshot.Profiles.Values.Single().DisplayName.ShouldBe("Mira Lane");
    profile = (await scenario.InMemoryProfileStore.FindAsync(profileId))!;
    profile.DisplayName.ShouldBe("My choice");
    profile.Email.ShouldBe("chosen@example.test");
  }

  public static async Task Show_Name_Differences_And_Protect_Stale_Selections_And_Personal_Edits()
  {
    using Scenario scenario = new();
    PrincipalId ownerPrincipalId = await scenario.CreateAsync();
    scenario.Graph.Name = "Mira Stone";
    DirectorySync.View previewView = await scenario.PreviewAsync();
    previewView.Rows!.SelectMany(directoryRow => DirectoryEndpoints.Project(directoryRow).Changes).ShouldContain(difference => difference.Before == "Mira Lane" && difference.After == "Mira Stone");
    scenario.Graph.Name = "Mira Hill";
    (await scenario.ApplyAsync(previewView)).DirectorySnapshot.History[0].Updated.ShouldBeEmpty();
    previewView = await scenario.PreviewAsync();
    Profile profile = (await scenario.InMemoryProfileStore.FindAsync(ProfileId.From(ownerPrincipalId.Value)))!;
    profile.Rename("My choice");
    profile.SetEmail("chosen@example.test");
    await scenario.InMemoryProfileStore.UpdateAsync(profile);
    (await scenario.ApplyAsync(previewView)).Notice!.ShouldContain("left untouched");
    (await scenario.DirectoryStore.FindAsync(ownerPrincipalId))!.DisplayName.ShouldBe("Mira Lane");
    DirectorySnapshot repeatDirectorySnapshot = (await scenario.ApplyAsync(await scenario.PreviewAsync())).DirectorySnapshot;
    repeatDirectorySnapshot.History[0].Updated.Length.ShouldBe(1);
    repeatDirectorySnapshot.History[0].Created.Length.ShouldBe(0);
    (await scenario.DirectoryStore.FindAsync(ownerPrincipalId))!.DisplayName.ShouldBe("Mira Hill");
    profile = (await scenario.InMemoryProfileStore.FindAsync(ProfileId.From(ownerPrincipalId.Value)))!;
    profile.DisplayName.ShouldBe("My choice");
    profile.Email.ShouldBe("chosen@example.test");
  }

  private sealed class StaffQuery(IDirectoryProfiles directoryProfiles)
  {
    internal Task<DirectoryProfile?> ReadAsync(PrincipalId principalId) => directoryProfiles.FindAsync(principalId);
  }

  public static async Task Match_Update_And_Lock_Only_By_Home_Handle()
  {
    using Scenario scenario = new();
    await scenario.EnableAsync();
    Guid foreign = Guid.NewGuid();
    PrincipalId principalId = await scenario.AddExistingAsync(scenario.Graph.Keys[0]);
    await scenario.InMemoryPrincipalStore.AddCredentialAsync(Credential.Create(principalId, CredentialType.EntraAccount,
      EntraAccountHandle.Encode(foreign, scenario.Graph.Keys[1]), EntraIssuerMaterial.FromTenantId(foreign), EntraIdTokenClaims.ProviderLabel));
    scenario.Graph.Count = 2;
    (await scenario.PreviewAsync()).Rows!.Single(directoryRow => directoryRow.DirectoryPerson.Id == scenario.Graph.Keys[1]).DirectoryChange.ShouldBe(DirectoryChange.New);
    scenario.Graph.Count = 1;
    (await scenario.ApplyAsync(await scenario.PreviewAsync())).DirectorySnapshot.Profiles.Values.Single().PrincipalId.ShouldBe(principalId);
    scenario.Graph.Name = "Updated Person";
    (await scenario.ApplyAsync(await scenario.PreviewAsync())).DirectorySnapshot.History[0].Updated.ShouldContain(principalId);
    scenario.Graph.Count = 0;
    (await scenario.ApplyAsync(await scenario.PreviewAsync())).DirectorySnapshot.History[0].Locked.ShouldContain(principalId);
  }

  public static async Task Resolve_Survivor_Before_Another_Apply()
  {
    using Scenario scenario = new();
    PrincipalId ownerPrincipalId = await scenario.CreateAsync();
    Principal survivorPrincipal = Principal.Create(PrincipalKind.Human);
    await scenario.InMemoryPrincipalStore.AddPrincipalAsync(survivorPrincipal);
    await scenario.InMemoryPrincipalStore.MergePrincipalAsync(ownerPrincipalId, survivorPrincipal.Id);
    StaffQuery staffQuery = new(scenario.DirectoryStore);
    (await staffQuery.ReadAsync(survivorPrincipal.Id))!.PrincipalId.ShouldBe(survivorPrincipal.Id);
    (await staffQuery.ReadAsync(ownerPrincipalId)).ShouldBeNull();
    (await scenario.ApplyAsync(await scenario.PreviewAsync())).DirectorySnapshot.Profiles.Values.Single().PrincipalId.ShouldBe(survivorPrincipal.Id);
  }

  public static async Task Skip_Unlinked_Members_But_Offer_To_Lock_Leavers()
  {
    using Scenario scenario = new();
    PrincipalId ownerPrincipalId = await scenario.CreateAsync();
    Credential credential = (await scenario.InMemoryPrincipalStore.ListCredentialsAsync(ownerPrincipalId)).Single();
    credential.Revoke();
    await scenario.InMemoryPrincipalStore.UpdateCredentialAsync(credential);
    DirectoryRow directoryRow = (await scenario.PreviewAsync()).Rows!.Single();
    directoryRow.DirectoryChange.ShouldBe(DirectoryChange.Skipped);
    directoryRow.Selected.ShouldBeFalse();
    directoryRow.Reason.ShouldBe("Credential revoked");
    scenario.Graph.Count = 0;
    (await scenario.PreviewAsync()).Rows!.Single().DirectoryChange.ShouldBe(DirectoryChange.Lock);
  }

  public static async Task Record_Departure_Even_When_Unticked_Or_Last_Administrator()
  {
    using Scenario scenario = new();
    PrincipalId ownerPrincipalId = await scenario.CreateAsync();
    await scenario.InMemoryPrincipalRoleStore.SetRoleIdsAsync(ownerPrincipalId, [RoleIds.AdministratorRoleId]);
    scenario.Graph.Count = 0;
    DirectorySync.View previewView = await scenario.PreviewAsync();
    await scenario.DirectorySync.ExecuteAsync(scenario.ActorPrincipalId, "apply", previewView.Revision, [], CancellationToken.None);
    (await scenario.DirectoryStore.FindAsync(ownerPrincipalId))!.Included.ShouldBeFalse();
    previewView = await scenario.PreviewAsync();
    previewView.Rows!.Single().Selected.ShouldBeFalse();
    DirectorySnapshot lockedDirectorySnapshot = (await scenario.DirectorySync.ExecuteAsync(scenario.ActorPrincipalId, "apply", previewView.Revision,
      scenario.Graph.Keys.ToHashSet(), CancellationToken.None)).DirectorySnapshot;
    lockedDirectorySnapshot.History[0].Refused.ShouldBe(1);
    lockedDirectorySnapshot.History[0].Locked.ShouldBeEmpty();
  }

  public static async Task Record_Manual_Lock_Departure_Without_Offering_Unlock()
  {
    using Scenario scenario = new();
    PrincipalId manualPrincipalId = await scenario.CreateAsync();
    await scenario.InMemoryAccountLockStore.RunAsync(manualPrincipalId, async () =>
    {
      Principal principal = (await scenario.InMemoryPrincipalStore.GetPrincipalAsync(manualPrincipalId))!;
      principal.Quarantine();
      await scenario.InMemoryPrincipalStore.UpdatePrincipalAsync(principal);
      return AccountLockEntry.FromPrincipal(manualPrincipalId, true, DateTimeOffset.UtcNow, scenario.ActorPrincipalId, null);
    }, CancellationToken.None);
    scenario.Graph.Count = 0;
    await scenario.ApplyAsync(await scenario.PreviewAsync());
    (await scenario.DirectoryStore.FindAsync(manualPrincipalId))!.Included.ShouldBeFalse();
    scenario.Graph.Count = 1;
    (await scenario.PreviewAsync()).Rows!.Single().Selected.ShouldBeFalse();
    (await scenario.InMemoryPrincipalStore.GetPrincipalAsync(manualPrincipalId))!.IsQuarantined.ShouldBeTrue();
  }

  public static async Task Concurrent_Applies_Create_Once_And_Only_Sync_Locks_Are_Reversed()
  {
    using Scenario scenario = new();
    await scenario.EnableAsync();
    PrincipalId secondPrincipalId = PrincipalId.New();
    DirectorySync.View previewView = await scenario.PreviewAsync();
    DirectorySync.View secondView = await scenario.PreviewAsync(secondPrincipalId);
    scenario.Graph.BothReadingTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    DirectorySync.View[] results = await Task.WhenAll(scenario.ApplyAsync(previewView), scenario.ApplyAsync(secondView, secondPrincipalId));
    results.Sum(view => view.DirectorySnapshot.History[0].Created.Length).ShouldBe(1);
    scenario.Graph.Count = 0;
    (await scenario.ApplyAsync(await scenario.PreviewAsync())).DirectorySnapshot.History[0].Locked.Length.ShouldBe(1);
    scenario.Graph.Count = 1;
    (await scenario.ApplyAsync(await scenario.PreviewAsync())).DirectorySnapshot.History[0].Unlocked.Length.ShouldBe(1);
  }

#if postgres
  public static async Task Postgres_Migrate_And_Serialize_Applies_With_Profile_And_Lock_Writes()
  {
    using Graph graph = new() { Count = 1 };
    using HttpClient httpClient = new(graph);
    InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
    await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create(true, false, PasskeyPromptMode.Soft));
    await using HostGraph hostGraph = await PostgresWebHost.CreateWebAsync(serviceCollection =>
    {
      serviceCollection.AddSingleton<ISiteSettingsStore>(inMemorySiteSettingsStore);
      serviceCollection.AddSingleton(Options.Create(new EntraAuthenticationOptions
        { ClientId = "app", TenantId = Guid.NewGuid().ToString(), ClientSecret = "synthetic" }));
      serviceCollection.AddSingleton(new DirectoryReader(httpClient, System.TimeProvider.System));
    });
    IServiceProvider serviceProvider = hostGraph.WebTestServerApplication!.WebApplicationHost.ServiceProvider;
    async Task<DirectorySync.View> RunAsync(PrincipalId principalId, DirectorySync.View? previewView = null)
    {
      await using AsyncServiceScope asyncServiceScope = serviceProvider.CreateAsyncScope();
      return await asyncServiceScope.ServiceProvider.GetRequiredService<DirectorySync>().ExecuteAsync(principalId,
        previewView is null ? "preview" : "apply", previewView?.Revision, [graph.Keys[0]], CancellationToken.None);
    }

    async Task<bool> TryApplyAsync(PrincipalId principalId, DirectorySync.View previewView)
    {
      try
      {
        await RunAsync(principalId, previewView);
        return true;
      }
      catch (DirectoryBusyException)
      {
        return false;
      }
    }

    PrincipalId firstPrincipalId = PrincipalId.New(), secondPrincipalId = PrincipalId.New();
    DirectorySync.View firstView = await RunAsync(firstPrincipalId);
    DirectorySync.View secondView = await RunAsync(secondPrincipalId);
    graph.BothReadingTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    bool[] completed = await Task.WhenAll(TryApplyAsync(firstPrincipalId, firstView), TryApplyAsync(secondPrincipalId, secondView));
    completed.ShouldContain(true);
    DirectorySnapshot directorySnapshot = (await RunAsync(firstPrincipalId)).DirectorySnapshot;
    PrincipalId ownerPrincipalId = directorySnapshot.History.SelectMany(directoryRun => directoryRun.Created).Single();
    await using AsyncServiceScope readAsyncServiceScope = serviceProvider.CreateAsyncScope();
    (await readAsyncServiceScope.ServiceProvider.GetRequiredService<IProfileStore>().FindAsync(ProfileId.From(ownerPrincipalId.Value)))!.DisplayName.ShouldBe(graph.Name);
    graph.Count = 0;
    (await RunAsync(firstPrincipalId, await RunAsync(firstPrincipalId))).DirectorySnapshot.History[0].Locked.Single().ShouldBe(ownerPrincipalId);
    graph.Count = 1;
    (await RunAsync(firstPrincipalId, await RunAsync(firstPrincipalId))).DirectorySnapshot.History[0].Unlocked.Single().ShouldBe(ownerPrincipalId);
    (await RunAsync(firstPrincipalId)).Rows!.Single().Reason.ShouldBe("Up to date");
  }

#endif
  private sealed class UnavailableProfiles : IProfileStore
  {
    public Task<IReadOnlyList<Profile>> FindManyAsync(IReadOnlyCollection<ProfileId> ids, CancellationToken cancellationToken = default) =>
      throw new TimeoutException("Profile storage unavailable");

    public Task<Profile?> FindAsync(ProfileId profileId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<IReadOnlyList<Profile>> SearchAsync(string term, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task RemoveAsync(ProfileId profileId, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task AddAsync(Profile profile, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task UpdateAsync(Profile profile, CancellationToken cancellationToken = default) => throw new NotSupportedException();
  }

  private sealed class Administrator : ICurrentPrincipalAccessor
  {
    internal PrincipalId PrincipalId { get; } = PrincipalId.New();
    public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) => Task.FromResult<PrincipalId?>(PrincipalId);
  }

  public static async Task Endpoint_Requires_Permission_Enabled_Sign_In_And_Antiforgery_And_Encodes_Names()
  {
    using Scenario scenario = new();
    scenario.Graph.Name = "<em>Mira</em>";
    Administrator administrator = new();
    HumanPermissionGrants humanPermissionGrants = new();
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder();
    webApplicationBuilder.WebHost.UseTestServer();
    IServiceCollection serviceCollection = webApplicationBuilder.Services;
    serviceCollection.AddSingleton<ICurrentPrincipalAccessor>(administrator);
    serviceCollection.AddSingleton(CallerPermissionCheckFactory.Create(administrator, humanPermissionGrants,
      NoHeldAgentScopes.SharedNoHeldAgentScopes));
    serviceCollection.AddSingleton(scenario.Options);
    serviceCollection.AddSingleton<ISiteSettingsStore>(scenario.InMemorySiteSettingsStore);
    serviceCollection.AddSingleton(scenario.DirectoryStore);
    serviceCollection.AddSingleton<IProfileStore, UnavailableProfiles>();
    string? revision = null;
    Exception? failureException = null;
    serviceCollection.AddScoped(_ => failureException is null ? scenario.DirectorySync : throw failureException);
    serviceCollection.AddAntiforgery();
    serviceCollection.AddAuthentication(IdentitySessionDefaults.Scheme)
      .AddCookie(IdentitySessionDefaults.Scheme, cookieAuthenticationOptions =>
      {
        cookieAuthenticationOptions.Events.OnRedirectToAccessDenied = redirectContext =>
        {
          redirectContext.Response.StatusCode = 403;
          return Task.CompletedTask;
        };
      });
    await using WebApplication webApplication = webApplicationBuilder.Build();
    webApplication.UseAuthentication();
    webApplication.MapGet("/session", (HttpContext httpContext) => httpContext.SignInAsync(IdentitySessionDefaults.Scheme,
      new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "admin")], IdentitySessionDefaults.Scheme))));
    webApplication.MapMethods("/directory", ["GET", "POST"], async (HttpContext httpContext) =>
    {
      DirectoryEndpoints directoryEndpoints = new(new HttpContextAccessor { HttpContext = httpContext });
      OneOf<MicrosoftAdministration.DirectoryData, SharedProblemDetails> result = HttpMethods.IsGet(httpContext.Request.Method)
        ? await directoryEndpoints.ReadAsync(httpContext.RequestAborted)
        : revision is not null
          ? await directoryEndpoints.ApplyAsync(httpContext.Request.Headers["RequestVerificationToken"].ToString(), revision, [scenario.Graph.Keys[0]], httpContext.RequestAborted)
          : await directoryEndpoints.PreviewAsync(httpContext.Request.Headers["RequestVerificationToken"].ToString(), httpContext.RequestAborted);
      return result.IsT0 ? Results.Json(result.AsT0) : Results.Json(result.AsT1, statusCode: result.AsT1.Status);
    });
    await webApplication.StartAsync();
    using HttpClient httpClient = webApplication.GetTestClient();
    httpClient.BaseAddress = new Uri("https://example.test");
    static string Cookies(HttpResponseMessage httpResponseMessage) =>
      string.Join("; ", httpResponseMessage.Headers.GetValues("Set-Cookie").Select(value => value.Split(';')[0]));
    using HttpResponseMessage sessionHttpResponseMessage = await httpClient.GetAsync("/session");
    string cookies = Cookies(sessionHttpResponseMessage);
    async Task<HttpResponseMessage> SendAsync(string? token = null)
    {
      using HttpRequestMessage httpRequestMessage = new(token is null ? HttpMethod.Get : HttpMethod.Post, "/directory");
      httpRequestMessage.Headers.TryAddWithoutValidation("Cookie", cookies);
      if (token is not null)
      {
        httpRequestMessage.Headers.TryAddWithoutValidation("RequestVerificationToken", token);
      }

      return await httpClient.SendAsync(httpRequestMessage);
    }

    await scenario.EnableAsync();
    (await SendAsync()).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    humanPermissionGrants.Grant(administrator.PrincipalId, PermissionIds.SettingsWrite);
    using HttpResponseMessage pageHttpResponseMessage = await SendAsync();
    pageHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    cookies += "; " + Cookies(pageHttpResponseMessage);
    string html = await pageHttpResponseMessage.Content.ReadAsStringAsync();
    string token = JsonNode.Parse(html)!["token"]!.ToString();
    (await SendAsync("")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    using HttpResponseMessage previewHttpResponseMessage = await SendAsync(token);
    JsonNode.Parse(await previewHttpResponseMessage.Content.ReadAsStringAsync())!["rows"]![0]!["name"]!.ToString().ShouldBe("<em>Mira</em>");
    revision = JsonNode.Parse(await previewHttpResponseMessage.Content.ReadAsStringAsync())!["revision"]!.ToString();
    using HttpResponseMessage appliedHttpResponseMessage = await SendAsync(token);
    appliedHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    JsonNode appliedJsonNode = JsonNode.Parse(await appliedHttpResponseMessage.Content.ReadAsStringAsync())!;
    appliedJsonNode["notice"]!.ToString().ShouldBe("Applied the reviewed selection.");
    appliedJsonNode["history"]![0]!["administrator"]!.ToString().ShouldBe("Unknown administrator");
    appliedJsonNode["history"]![0]!["created"]!.AsArray().Count.ShouldBe(1);
    revision = null;
    failureException = new DirectoryBusyException();
    using HttpResponseMessage busyHttpResponseMessage = await SendAsync(token);
    busyHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    (await busyHttpResponseMessage.Content.ReadAsStringAsync()).ShouldContain("Another directory run is active");
    failureException = new InvalidOperationException("private storage details");
    using HttpResponseMessage errorHttpResponseMessage = await SendAsync(token);
    errorHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
    string error = await errorHttpResponseMessage.Content.ReadAsStringAsync();
    error.ShouldContain("check storage");
    error.ShouldNotContain("private storage details");
    error.ShouldNotContain("Another directory run");
    SiteSettings siteSettings = (await scenario.InMemorySiteSettingsStore.GetAsync())!;
    siteSettings.ReplacePolicy(false, false, PasskeyPromptMode.Soft);
    await scenario.InMemorySiteSettingsStore.UpdateAsync(siteSettings);
    (await SendAsync(token)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
  }
}
