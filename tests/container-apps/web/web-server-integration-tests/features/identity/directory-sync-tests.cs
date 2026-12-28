#region Purpose
// Drive the real directory workflow with fake paged HTTP responses and in-directoryMemory identity stores.
#endregion

namespace DirectorySyncTests;

internal class DirectorySync_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<DirectorySync_Given_>();

  private sealed class Graph : HttpMessageHandler
  {
    internal Guid[] Keys { get; } = Enumerable.Range(0, 9).Select(_ => Guid.NewGuid()).ToArray();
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
      return Reply(HttpStatusCode.OK, page);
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
    DirectoryAccounts directoryAccounts = new(inMemoryPrincipalStore, inMemoryProfileStore, accountLockService, new LicensedMembers(), options);
    InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
    await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create(true, false, PasskeyPromptMode.Soft));
    DirectorySync directorySync = new(directoryStore, directoryAccounts, new DirectoryReader(httpClient, System.TimeProvider.System), options, inMemorySiteSettingsStore, System.TimeProvider.System);
    Task<DirectorySync.View> Run(string action, string? revision = null, HashSet<Guid>? excluded = null) =>
      directorySync.ExecuteAsync(action, revision, excluded ?? [], CancellationToken.None);

    graph.Denied = true;
    (await Run("preview")).DirectorySnapshot.DirectoryPhase.ShouldBe(DirectoryPhase.Waiting);
    graph.Denied = false;
    DirectorySync.View previewView = await Run("preview");
    previewView.Rows!.Count.ShouldBe(9);
    graph.Retries.ShouldBe(3);
    previewView.DirectorySnapshot.Profiles.ShouldBeEmpty();
    (await Run("now")).DirectorySnapshot.Profiles.ShouldBeEmpty();
    DirectorySnapshot firstDirectorySnapshot = (await Run("confirm", previewView.DirectorySnapshot.Revision, [graph.Keys[8]])).DirectorySnapshot;
    firstDirectorySnapshot.History[0].Created.ShouldBe(8);
    firstDirectorySnapshot.Profiles.ContainsKey(graph.Keys[8]).ShouldBeFalse();
    PrincipalId ownerPrincipalId = firstDirectorySnapshot.Profiles[graph.Keys[0]].PrincipalId;
    Profile profile = (await inMemoryProfileStore.FindAsync(ProfileId.From(ownerPrincipalId.Value)))!;
    profile.Rename("My choice");
    profile.SetEmail("chosen@example.test");
    await inMemoryProfileStore.UpdateAsync(profile);
    graph.Name = "Mira Hill";
    graph.FailSecond = true;
    (await Run("now")).DirectorySnapshot.Profiles[graph.Keys[0]].DisplayName.ShouldBe("Mira Lane");
    graph.FailSecond = false;
    DirectorySnapshot repeatDirectorySnapshot = (await Run("now")).DirectorySnapshot;
    repeatDirectorySnapshot.History[0].Matched.ShouldBe(8);
    repeatDirectorySnapshot.History[0].Created.ShouldBe(0);
    (await directoryStore.FindAsync(ownerPrincipalId))!.DisplayName.ShouldBe("Mira Hill");
    profile = (await inMemoryProfileStore.FindAsync(ProfileId.From(ownerPrincipalId.Value)))!;
    profile.DisplayName.ShouldBe("My choice");
    profile.Email.ShouldBe("chosen@example.test");
    Principal survivorPrincipal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(survivorPrincipal);
    await inMemoryPrincipalStore.MergePrincipalAsync(ownerPrincipalId, survivorPrincipal.Id);
    (await Run("now")).DirectorySnapshot.Profiles[graph.Keys[0]].PrincipalId.ShouldBe(survivorPrincipal.Id);
    await inMemoryPrincipalRoleStore.SetRoleIdsAsync(survivorPrincipal.Id, [RoleIds.AdministratorRoleId]);
    graph.Count = 0;
    DirectorySnapshot pausedDirectorySnapshot = (await Run("now")).DirectorySnapshot;
    pausedDirectorySnapshot.DirectoryPhase.ShouldBe(DirectoryPhase.Brake);
    pausedDirectorySnapshot.History[0].Locked.ShouldBe(0);
    DirectorySnapshot approvedDirectorySnapshot = (await Run("approve", pausedDirectorySnapshot.Revision)).DirectorySnapshot;
    approvedDirectorySnapshot.History[0].Refused.ShouldBe(1);
    approvedDirectorySnapshot.History[0].Locked.ShouldBe(7);
    graph.Count = 9;
    (await Run("now")).DirectorySnapshot.History[0].Unlocked.ShouldBe(7);
    PrincipalId manualPrincipalId = firstDirectorySnapshot.Profiles[graph.Keys[1]].PrincipalId;
    await inMemoryAccountLockStore.RunAsync(manualPrincipalId, async () =>
    {
      Principal principal = (await inMemoryPrincipalStore.GetPrincipalAsync(manualPrincipalId))!;
      principal.Quarantine();
      await inMemoryPrincipalStore.UpdatePrincipalAsync(principal);
      return AccountLockEntry.FromPrincipal(manualPrincipalId, true, DateTimeOffset.UtcNow, survivorPrincipal.Id, null);
    }, CancellationToken.None);
    await Run("now");
    (await inMemoryPrincipalStore.GetPrincipalAsync(manualPrincipalId))!.IsQuarantined.ShouldBeTrue();
    graph.Denied = true;
    (await Run("now")).DirectorySnapshot.DirectoryPhase.ShouldBe(DirectoryPhase.PermissionLost);
    graph.Expired = true;
    (await Run("preview")).DirectorySnapshot.DirectoryPhase.ShouldBe(DirectoryPhase.SecretExpired);
    (await Run("off")).DirectorySnapshot.Profiles.Count.ShouldBe(8);
  }
}
