#region Purpose
// Drive the real directory workflow with fake paged HTTP responses and in-memory identity stores.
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
    internal string Name { get; set; } = "Mira Lane";

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage httpRequestMessage, CancellationToken cancellationToken)
    {
      static Task<HttpResponseMessage> Reply(HttpStatusCode httpStatusCode, object data) =>
        Task.FromResult(new HttpResponseMessage(httpStatusCode) { Content = System.Net.Http.Json.JsonContent.Create(data) });
      if (httpRequestMessage.Method == HttpMethod.Post)
      {
        return Reply(Expired ? HttpStatusCode.Unauthorized : HttpStatusCode.OK, new { access_token = "fake" });
      }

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
          assignedLicenses = new[] { new { } }, userType = "Member"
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

  public static async Task Preview_Should_Require_Complete_Read_And_Explicit_Approval()
  {
    using Graph graph = new();
    using HttpClient httpClient = new(graph);
    using MemoryMergeBoundary memoryMergeBoundary = new();
    using DirectoryMemory directoryMemory = new();
    await using ServiceProvider serviceProvider = new ServiceCollection().BuildServiceProvider();
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    InMemoryProfileStore inMemoryProfileStore = new();
    InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new(memoryMergeBoundary);
    InMemoryAccountLockStore inMemoryAccountLockStore = new(memoryMergeBoundary);
    EffectiveRolesResolver effectiveRolesResolver = new(inMemoryPrincipalRoleStore, Options.Create(new BootstrapAdministratorOptions
      { BootstrapAdministratorPrincipalIds = [] }), inMemoryPrincipalStore);
    AccountLockService accountLockService = new(inMemoryAccountLockStore, inMemoryPrincipalStore, effectiveRolesResolver, new InMemoryRolePermissionStore(new InMemoryRoleStore()), System.TimeProvider.System);
    IOptions<EntraAuthenticationOptions> options = Options.Create(new EntraAuthenticationOptions
      { ClientId = "app", TenantId = Guid.NewGuid().ToString(), ClientSecret = "synthetic" });
    DirectoryStore directoryStore = new(directoryMemory, serviceProvider, options);
    DirectoryAccounts directoryAccounts = new(inMemoryPrincipalStore, inMemoryProfileStore, accountLockService, inMemoryAccountLockStore, new LicensedMembers(), options);
    InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
    await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create(true, false, PasskeyPromptMode.Soft));
    using Microsoft.Extensions.Caching.Memory.MemoryCache memoryCache = new(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
    DirectorySync directorySync = new(directoryStore, directoryAccounts, new DirectoryReader(httpClient, System.TimeProvider.System),
      options, inMemorySiteSettingsStore, System.TimeProvider.System, memoryCache);
    PrincipalId actorPrincipalId = PrincipalId.New();
    Task<DirectorySync.View> Preview(PrincipalId? otherPrincipalId = null) =>
      directorySync.ExecuteAsync(otherPrincipalId ?? actorPrincipalId, "preview", null, [], CancellationToken.None);
    Task<DirectorySync.View> Apply(DirectorySync.View view, PrincipalId? otherPrincipalId = null) =>
      directorySync.ExecuteAsync(otherPrincipalId ?? actorPrincipalId, "apply", view.Revision,
        view.Rows!.Where(directoryRow => directoryRow.Selected).Select(directoryRow => directoryRow.DirectoryPerson.Id).ToHashSet(), CancellationToken.None);

    var existingPrincipal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(existingPrincipal);
    Guid tenant = options.Value.HomeTenantId!.Value;
    await inMemoryPrincipalStore.AddCredentialAsync(Credential.Create(existingPrincipal.Id, CredentialType.EntraAccount,
      EntraAccountHandle.Encode(tenant, graph.Keys[7]), EntraIssuerMaterial.FromTenantId(tenant), EntraIdTokenClaims.ProviderLabel));
    graph.Denied = true;
    (await Preview()).Notice!.ShouldContain("User.Read.All");
    graph.Denied = false;
    DirectorySync.View previewView = await Preview();
    previewView.Rows!.Count.ShouldBe(9);
    graph.Retries.ShouldBe(3);
    previewView.DirectorySnapshot.Profiles.ShouldBeEmpty();
    DirectorySnapshot firstDirectorySnapshot = (await directorySync.ExecuteAsync(actorPrincipalId, "apply", previewView.Revision,
      graph.Keys.Take(8).ToHashSet(), CancellationToken.None)).DirectorySnapshot;
    firstDirectorySnapshot.History[0].Created.Length.ShouldBe(7);
    firstDirectorySnapshot.History[0].Updated.Single().ShouldBe(existingPrincipal.Id);
    firstDirectorySnapshot.History[0].ActorPrincipalId.ShouldBe(actorPrincipalId);
    firstDirectorySnapshot.Profiles.ContainsKey(graph.Keys[8]).ShouldBeFalse();
    (await Preview()).Rows!.Single(directoryRow => directoryRow.DirectoryPerson.Id == graph.Keys[8]).Selected.ShouldBeFalse();
    PrincipalId ownerPrincipalId = firstDirectorySnapshot.Profiles[graph.Keys[0]].PrincipalId;
    graph.Name = "Mira Stone";
    previewView = await Preview();
    graph.Name = "Mira Hill";
    (await Apply(previewView)).DirectorySnapshot.History[0].Updated.ShouldBeEmpty();
    previewView = await Preview();
    Profile profile = (await inMemoryProfileStore.FindAsync(ProfileId.From(ownerPrincipalId.Value)))!;
    profile.Rename("My choice");
    profile.SetEmail("chosen@example.test");
    await inMemoryProfileStore.UpdateAsync(profile);
    DirectorySync.View staleView = await Apply(previewView);
    staleView.Notice!.ShouldContain("left untouched");
    staleView.DirectorySnapshot.History[0].Updated.Length.ShouldBe(7);
    graph.FailSecond = true;
    (await Preview()).Rows.ShouldBeNull();
    (await directoryStore.FindAsync(ownerPrincipalId))!.DisplayName.ShouldBe("Mira Lane");
    graph.FailSecond = false;
    DirectorySnapshot repeatDirectorySnapshot = (await Apply(await Preview())).DirectorySnapshot;
    repeatDirectorySnapshot.History[0].Updated.Length.ShouldBe(1);
    repeatDirectorySnapshot.History[0].Created.Length.ShouldBe(0);
    (await directoryStore.FindAsync(ownerPrincipalId))!.DisplayName.ShouldBe("Mira Hill");
    profile = (await inMemoryProfileStore.FindAsync(ProfileId.From(ownerPrincipalId.Value)))!;
    profile.DisplayName.ShouldBe("My choice");
    profile.Email.ShouldBe("chosen@example.test");
    Principal survivorPrincipal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(survivorPrincipal);
    await inMemoryPrincipalStore.MergePrincipalAsync(ownerPrincipalId, survivorPrincipal.Id);
    (await Apply(await Preview())).DirectorySnapshot.Profiles[graph.Keys[0]].PrincipalId.ShouldBe(survivorPrincipal.Id);
    await inMemoryPrincipalRoleStore.SetRoleIdsAsync(survivorPrincipal.Id, [RoleIds.AdministratorRoleId]);
    graph.Count = 0;
    previewView = await Preview();
    previewView.Rows!.Count(directoryRow => directoryRow.DirectoryChange == DirectoryChange.Lock).ShouldBe(8);
    await directorySync.ExecuteAsync(actorPrincipalId, "apply", previewView.Revision, [], CancellationToken.None);
    previewView = await Preview();
    previewView.Rows!.Any(directoryRow => directoryRow.Selected).ShouldBeFalse();
    DirectorySnapshot lockedDirectorySnapshot = (await directorySync.ExecuteAsync(actorPrincipalId, "apply", previewView.Revision,
      graph.Keys.ToHashSet(), CancellationToken.None)).DirectorySnapshot;
    lockedDirectorySnapshot.History[0].Refused.ShouldBe(1);
    lockedDirectorySnapshot.History[0].Locked.Length.ShouldBe(7);
    graph.Count = 9;
    (await Apply(await Preview())).DirectorySnapshot.History[0].Unlocked.Length.ShouldBe(7);
    PrincipalId manualPrincipalId = firstDirectorySnapshot.Profiles[graph.Keys[1]].PrincipalId;
    await inMemoryAccountLockStore.RunAsync(manualPrincipalId, async () =>
    {
      Principal principal = (await inMemoryPrincipalStore.GetPrincipalAsync(manualPrincipalId))!;
      principal.Quarantine();
      await inMemoryPrincipalStore.UpdatePrincipalAsync(principal);
      return AccountLockEntry.FromPrincipal(manualPrincipalId, true, DateTimeOffset.UtcNow, survivorPrincipal.Id, null);
    }, CancellationToken.None);
    previewView = await Preview();
    previewView.Rows!.Single(directoryRow => directoryRow.OwnerPrincipalId == manualPrincipalId).Selected.ShouldBeFalse();
    PrincipalId secondPrincipalId = PrincipalId.New();
    DirectorySync.View secondView = await Preview(secondPrincipalId);
    Task<DirectorySync.View> SelectLast(DirectorySync.View view, PrincipalId principalId) =>
      directorySync.ExecuteAsync(principalId, "apply", view.Revision, [graph.Keys[8]], CancellationToken.None);
    graph.BothReadingTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    DirectorySync.View[] results = await Task.WhenAll(SelectLast(previewView, actorPrincipalId), SelectLast(secondView, secondPrincipalId));
    results.Sum(view => view.DirectorySnapshot.History[0].Created.Length).ShouldBe(1);
    (await inMemoryPrincipalStore.GetPrincipalAsync(manualPrincipalId))!.IsQuarantined.ShouldBeTrue();
    graph.Expired = true;
    (await Preview()).Notice!.ShouldContain("credential");
  }
}
