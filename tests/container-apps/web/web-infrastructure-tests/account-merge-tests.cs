#region Purpose
// Exercise the actual merge boundary against migrated Postgres databases.
#endregion

namespace PrincipalStoreContract_.Ef;

internal class AccountMergeTests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AccountMergeTests>();

  private sealed class FailStep : IAccountMergeStep
  {
    public Task ApplyAsync(MergeRequest mergeRequest, CancellationToken cancellationToken) =>
      throw new InvalidOperationException("Injected failure");
  }

  public static async Task Every_step_rolls_back_and_success_preserves_history()
  {
    if (EfFixture.ShouldSkip()) return;
    await using PostgresDbContext postgresDbContext = EfPrincipalStoreFactory.CreateContext();
    EfPrincipalStore efPrincipalStore = new(postgresDbContext);
    EfPrincipalRoleStore efPrincipalRoleStore = new(postgresDbContext);
    EfCreditLedger efCreditLedger = new(postgresDbContext, System.TimeProvider.System);
    EfFeedbackStore efFeedbackStore = new(postgresDbContext);
    EfProfileStore efProfileStore = new(postgresDbContext);
    EfAgentHumanLinkStore efAgentHumanLinkStore = new(postgresDbContext);
    EfProtectedSecretStore efProtectedSecretStore = new(postgresDbContext, new EphemeralDataProtectionProvider(),
      NullLogger<EfProtectedSecretStore>.Instance);
    Principal sourcePrincipal = Principal.Create(PrincipalKind.Human);
    Principal targetPrincipal = Principal.Create(PrincipalKind.Human);
    await efPrincipalStore.AddPrincipalAsync(sourcePrincipal);
    await efPrincipalStore.AddPrincipalAsync(targetPrincipal);
    Credential credential = Credential.Create(sourcePrincipal.Id, CredentialType.Passkey, [1], [2]);
    await efPrincipalStore.AddCredentialAsync(credential);
    await efPrincipalRoleStore.SetRoleIdsAsync(sourcePrincipal.Id, [RoleIds.AdministratorRoleId]);
    await efCreditLedger.CreditAsync(sourcePrincipal.Id, 12m, "initial");
    DateTimeOffset now = DateTimeOffset.UtcNow;
    FeedbackItem feedbackItem = FeedbackItem.File(sourcePrincipal.Id, FeedbackKind.Complaint, "Title", "Body", now);
    feedbackItem.AddFilerReply(sourcePrincipal.Id, "First", now);
    await efFeedbackStore.AddAsync(feedbackItem);
    var sourceProfileId = ProfileId.From(sourcePrincipal.Id.Value);
    await efProfileStore.AddAsync(Profile.Create(sourceProfileId, "Ada", "en-US", "US", "system"));
    AgentHumanLink agentHumanLink = AgentHumanLink.Create(PrincipalId.New(), sourcePrincipal.Id);
    agentHumanLink.Approve();
    agentHumanLink.SetGrant(true, [], null, now);
    await efAgentHumanLinkStore.AddAsync(agentHumanLink);
    string source = UserChatTargetNames.NameFor(sourcePrincipal.Id);
    string target = UserChatTargetNames.NameFor(targetPrincipal.Id);
    await efProtectedSecretStore.SetAsync(source, UserChatTargetNames.PurposeFor(sourcePrincipal.Id), "test-only", "only", sourcePrincipal.Id, now, default);
    EffectiveRolesResolver effectiveRolesResolver = new(efPrincipalRoleStore, Options.Create(new BootstrapAdministratorOptions()), efPrincipalStore);
    ServiceCollection serviceCollection = new();
    InMemoryIdentityStoresModule.ConfigureServices(serviceCollection, new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
    EfMergeBoundary.ConfigureDurableMerge(serviceCollection);
    serviceCollection.AddSingleton(postgresDbContext);
    serviceCollection.AddSingleton<IPrincipalRoleStore>(efPrincipalRoleStore);
    serviceCollection.AddSingleton<IAgentHumanLinkStore>(efAgentHumanLinkStore);
    serviceCollection.AddSingleton<IEffectiveRolesResolver>(effectiveRolesResolver);
    serviceCollection.AddSingleton<IRolePermissionStore>(new EfRolePermissionStore(postgresDbContext));
    serviceCollection.AddSingleton<IProfileStore>(efProfileStore);
    serviceCollection.AddSingleton<IProfileAvatarStore>(new EfProfileAvatarStore(postgresDbContext));
    serviceCollection.AddSingleton<ICreditLedger>(efCreditLedger);
    serviceCollection.AddSingleton<IProtectedSecretStore>(efProtectedSecretStore);
    await using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    IAccountMergeStep[] steps = [.. serviceProvider.GetServices<IAccountMergeStep>().OrderByDescending(accountMergeStep => accountMergeStep.RequiresOriginalRoles)];
    steps[0].ShouldBeOfType<AgentLinkMergeStep>();
    EfRoleStore efRoleStore = new(postgresDbContext);
    Role adminRole = (await efRoleStore.FindAsync(RoleIds.AdministratorRoleId))!;
    adminRole.SetPermissions(["admin.access", "profile.read"]);
    Role memberRole = (await efRoleStore.FindAsync(RoleIds.MemberRoleId))!;
    memberRole.SetPermissions(["profile.read", "settings.read"]);
    await efRoleStore.UpdateAsync(adminRole);
    await efRoleStore.UpdateAsync(memberRole);
    AgentHumanLink targetAgentHumanLink = AgentHumanLink.Create(PrincipalId.New(), targetPrincipal.Id);
    targetAgentHumanLink.Approve();
    targetAgentHumanLink.SetGrant(false, ["profile.read", "admin.access"], null, now);
    await efAgentHumanLinkStore.AddAsync(targetAgentHumanLink);
    EfMergeBoundary efMergeBoundary = new(postgresDbContext);
    for (int count = 1; count <= steps.Length; count++)
    {
      AccountMerger failingAccountMerger = new(efPrincipalStore, efMergeBoundary, [.. steps.Take(count), new FailStep()]);
      InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>(
        () => failingAccountMerger.MergeAsync(credential, targetPrincipal.Id, default));
      invalidOperationException.Message.ShouldBe("Injected failure");
      postgresDbContext.ChangeTracker.Clear();
      (await efPrincipalStore.GetPrincipalAsync(sourcePrincipal.Id))!.IsActive.ShouldBeTrue();
      (await efPrincipalStore.GetCredentialAsync(credential.Id))!.PrincipalId.ShouldBe(sourcePrincipal.Id);
      (await efPrincipalRoleStore.GetRoleIdsAsync(sourcePrincipal.Id)).ShouldContain(RoleIds.AdministratorRoleId);
      (await efPrincipalRoleStore.GetRoleIdsAsync(targetPrincipal.Id)).ShouldBeEmpty();
      (await efCreditLedger.GetBalanceAsync(sourcePrincipal.Id)).ShouldBe(12m);
      (await efCreditLedger.GetBalanceAsync(targetPrincipal.Id)).ShouldBe(0m);
      (await efFeedbackStore.FindAsync(feedbackItem.Id))!.OwnerPrincipalId.ShouldBe(sourcePrincipal.Id);
      (await efProfileStore.FindAsync(sourceProfileId)).ShouldNotBeNull();
      (await efProtectedSecretStore.FindAsync(source, default)).ShouldNotBeNull();
      (await efProtectedSecretStore.FindAsync(target, default)).ShouldBeNull();
      (await efAgentHumanLinkStore.FindAsync(agentHumanLink.Id))!.HumanPrincipalId.ShouldBe(sourcePrincipal.Id);
      (await postgresDbContext.AccountMergesDbSet.CountAsync()).ShouldBe(0);
    }

    AccountMerger accountMerger = new(efPrincipalStore, efMergeBoundary, steps.Reverse());
    await accountMerger.MergeAsync(credential, targetPrincipal.Id, default);
    AccountMerge accountMerge = await postgresDbContext.AccountMergesDbSet.SingleAsync();
    await efMergeBoundary.RunAsync(new MergeRequest(accountMerge.Id, sourcePrincipal.Id, targetPrincipal.Id, credential.Id, now),
      () => throw new InvalidOperationException("Replay ran twice"), default);
    (await efPrincipalRoleStore.GetRoleIdsAsync(sourcePrincipal.Id)).ShouldBeEmpty();
    (await efPrincipalRoleStore.GetRoleIdsAsync(targetPrincipal.Id)).ShouldContain(RoleIds.AdministratorRoleId);
    (await efPrincipalRoleStore.GetRoleIdsAsync(targetPrincipal.Id)).ShouldContain(RoleIds.MemberRoleId);
    (await efCreditLedger.GetBalanceAsync(sourcePrincipal.Id)).ShouldBe(0m);
    (await efCreditLedger.CreditAsync(sourcePrincipal.Id, 3m, "late")).ShouldBe(15m);
    (await efCreditLedger.CreditAsync(sourcePrincipal.Id, 3m, "late")).ShouldBe(15m);
    (await efProtectedSecretStore.UnprotectAsync(target, UserChatTargetNames.PurposeFor(targetPrincipal.Id), default)).ShouldBe("test-only");
    (await efProtectedSecretStore.FindAsync(source, default)).ShouldBeNull();
    (await efProfileStore.FindAsync(sourceProfileId)).ShouldBeNull();
    (await efProfileStore.FindAsync(ProfileId.From(targetPrincipal.Id.Value)))!.DisplayName.ShouldBe("Ada");
    FeedbackItem movedFeedbackItem = (await efFeedbackStore.FindAsync(feedbackItem.Id))!;
    movedFeedbackItem.OwnerPrincipalId.ShouldBe(targetPrincipal.Id);
    movedFeedbackItem.Activity.Single().AuthorPrincipalId.ShouldBe(sourcePrincipal.Id);
    movedFeedbackItem.AddFilerReply(targetPrincipal.Id, "Second", now.AddMinutes(1));
    (await efFeedbackStore.UpdateAsync(movedFeedbackItem)).ShouldBeTrue();
    AgentHumanLink movedAgentHumanLink = (await efAgentHumanLinkStore.FindAsync(agentHumanLink.Id))!;
    movedAgentHumanLink.HumanPrincipalId.ShouldBe(targetPrincipal.Id);
    movedAgentHumanLink.GrantsAllPermissions.ShouldBeFalse();
    movedAgentHumanLink.GrantedPermissionIds.Order().ShouldBe(["admin.access", "profile.read"]);
    (await efAgentHumanLinkStore.FindAsync(targetAgentHumanLink.Id))!.GrantedPermissionIds.ShouldBe(["profile.read"]);
    UserChatTargetNames.TryGetOwner(source, out PrincipalId ownerPrincipalId).ShouldBeTrue();
    ownerPrincipalId.ShouldBe(sourcePrincipal.Id);
    await Should.ThrowAsync<MergedAccountException>(() => efPrincipalRoleStore.SetRoleIdsAsync(sourcePrincipal.Id, [RoleIds.MemberRoleId]));
    await Should.ThrowAsync<MergedAccountException>(() => efAgentHumanLinkStore.AddAsync(AgentHumanLink.Create(PrincipalId.New(), sourcePrincipal.Id)));
    await Should.ThrowAsync<MergedAccountException>(() => efProfileStore.AddAsync(Profile.Create(sourceProfileId, "Late", "en-US", "US", "system")));
    await Should.ThrowAsync<MergedAccountException>(() => new EfProfileAvatarStore(postgresDbContext).SaveAsync(new(sourceProfileId, "image/png", "hash", [1], now)));
    await Should.ThrowAsync<MergedAccountException>(() => efFeedbackStore.AddAsync(FeedbackItem.File(sourcePrincipal.Id, FeedbackKind.Complaint, "Late", "Body", now)));
    await Should.ThrowAsync<MergedAccountException>(() => new EfFeedbackAttachmentStore(postgresDbContext).AddAsync(
      FeedbackAttachment.Create(sourcePrincipal.Id, "late.png", "image/png", 1, now)));
    await Should.ThrowAsync<MergedAccountException>(() => efProtectedSecretStore.SetAsync(source, UserChatTargetNames.PurposeFor(sourcePrincipal.Id), "late", "late", sourcePrincipal.Id, now, default));
  }

  private static readonly Dictionary<string, (Type? Step, string Moves, string History)> Rules = new()
  {
    ["identity.principals"] = (typeof(EfPrincipalStore), "TrustTier DisplayName", "Id MergedIntoPrincipalId"),
    ["identity.credentials"] = (typeof(EfPrincipalStore), "PrincipalId", "PrincipalId"),
    ["identity.account_merges"] = (null, "", "SourcePrincipalId TargetPrincipalId CredentialId"),
    ["identity.principal_roles"] = (typeof(RoleMergeStep), "PrincipalId", ""),
    ["identity.principal_agent_scopes"] = (null, "", "PrincipalId"),
    ["identity.roles"] = default,
    ["identity.role_permissions"] = default,
    ["identity.role_agent_scopes"] = default,
    ["identity.site_settings"] = default,
    ["payments.credit_balances"] = (typeof(CreditMergeStep), "PrincipalId", ""),
    ["payments.credit_receipts"] = (null, "", "PrincipalId"),
    ["payments.credit_debits"] = (null, "", "PrincipalId"),
    ["payments.consumed_payment_references"] = default,
    ["feedback.feedback_items"] = (typeof(FeedbackMergeStep), "OwnerPrincipalId", "FiledByAgentPrincipalId"),
    ["feedback.feedback_activity"] = (null, "", "AuthorPrincipalId ActingAgentPrincipalId"),
    ["feedback.feedback_attachments"] = (typeof(FeedbackMergeStep), "OwnerPrincipalId", "StorageKey"),
    ["feedback.feedback_attachment_bytes"] = (null, "", "StorageKey"),
    ["profiles.profiles"] = (typeof(ProfileMergeStep), "Id", ""),
    ["profiles.profile_avatars"] = (typeof(ProfileMergeStep), "ProfileId", ""),
    ["agent_links.agent_links"] = (typeof(AgentLinkMergeStep), "HumanPrincipalId", "AgentPrincipalId HumanPrincipalId"),
    ["secrets.protected_secrets"] = (typeof(ChatKeyMergeStep), "Name Purpose", "SetByPrincipalId"),
    ["data_protection.keys"] = default
  };

  private static bool Covered(string table, IEnumerable<(string Name, Type Type)> columns, HashSet<Type> registered)
  {
    if (!Rules.TryGetValue(table, out (Type? Step, string Moves, string History) rule)) return false;
    if (!string.IsNullOrEmpty(rule.Moves) && (rule.Step is null || !registered.Contains(rule.Step))) return false;
    string[] declared = $"{rule.Moves} {rule.History}".Split(' ', StringSplitOptions.RemoveEmptyEntries);
    var mapped = columns.ToDictionary(column => column.Name, column => column.Type);
    return declared.All(mapped.ContainsKey) && mapped.All(keyValuePair =>
      !IsAccountType(keyValuePair.Value) || declared.Contains(keyValuePair.Key));
  }

  private static bool IsAccountType(Type type)
  {
    type = Nullable.GetUnderlyingType(type) ?? type;
    return type == typeof(PrincipalId) || type == typeof(ProfileId);
  }

  public static void Tables_and_steps_are_complete()
  {
    using PostgresDbContext postgresDbContext = new(new DbContextOptionsBuilder<PostgresDbContext>().UseNpgsql().Options);
    Microsoft.Extensions.DependencyInjection.ServiceCollection serviceCollection = new();
    InMemoryIdentityStoresModule.ConfigureServices(serviceCollection, new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
    EfMergeBoundary.ConfigureDurableMerge(serviceCollection);
    HashSet<Type> registered = [typeof(EfPrincipalStore)];
    foreach (Microsoft.Extensions.DependencyInjection.ServiceDescriptor serviceDescriptor in serviceCollection)
    {
      if (serviceDescriptor.ServiceType == typeof(IAccountMergeStep)) registered.Add(serviceDescriptor.ImplementationType!);
    }

    foreach (ITable table in postgresDbContext.Model.GetRelationalModel().Tables)
    {
      string name = $"{table.Schema}.{table.Name}";
      Covered(name, table.Columns.Select(column => (column.Name, column.PropertyMappings.Select(columnMapping => columnMapping.Property.ClrType)
        .FirstOrDefault(IsAccountType) ?? typeof(object))), registered).ShouldBeTrue(name);
    }

    Covered("unknown.table", [], registered).ShouldBeFalse();
    Covered("identity.roles", [("ApprovedBy", typeof(PrincipalId?))], registered).ShouldBeFalse();
    Covered("identity.roles", [("OwnerId", typeof(ProfileId))], registered).ShouldBeFalse();
    Covered("profiles.profiles", [("Other", typeof(Guid))], registered).ShouldBeFalse();
    registered.Remove(typeof(RoleMergeStep));
    Covered("identity.principal_roles", [("PrincipalId", typeof(PrincipalId))], registered).ShouldBeFalse();
  }

  private static PostgresDbContext AnotherContext(PostgresDbContext postgresDbContext) =>
    new(new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(postgresDbContext.Database.GetConnectionString(), PostgresRetryPolicy.Configure).Options);

  public static async Task Opposite_merges_serialize_and_only_one_succeeds()
  {
    if (EfFixture.ShouldSkip()) return;
    await using PostgresDbContext postgresDbContext = EfPrincipalStoreFactory.CreateContext();
    await using PostgresDbContext otherPostgresDbContext = AnotherContext(postgresDbContext);
    EfPrincipalStore efPrincipalStore = new(postgresDbContext);
    Principal leftPrincipal = Principal.Create(PrincipalKind.Human);
    Principal rightPrincipal = Principal.Create(PrincipalKind.Human);
    await efPrincipalStore.AddPrincipalAsync(leftPrincipal);
    await efPrincipalStore.AddPrincipalAsync(rightPrincipal);
    Credential leftCredential = Credential.Create(leftPrincipal.Id, CredentialType.Passkey, [1], [1]);
    Credential rightCredential = Credential.Create(rightPrincipal.Id, CredentialType.Passkey, [2], [2]);
    await efPrincipalStore.AddCredentialAsync(leftCredential);
    await efPrincipalStore.AddCredentialAsync(rightCredential);

    static async Task<bool> TryAsync(PostgresDbContext postgresDbContext, Credential credential, PrincipalId principalId)
    {
      AccountMerger accountMerger = new(new EfPrincipalStore(postgresDbContext), new EfMergeBoundary(postgresDbContext), []);
      try
      {
        await accountMerger.MergeAsync(credential, principalId, default);
        return true;
      }
      catch (InvalidOperationException invalidOperationException) when (invalidOperationException.Message.StartsWith("A merge requires", StringComparison.Ordinal))
      {
        return false;
      }
    }

    bool[] results = await Task.WhenAll(TryAsync(postgresDbContext, leftCredential, rightPrincipal.Id),
      TryAsync(otherPostgresDbContext, rightCredential, leftPrincipal.Id));
    results.Count(success => success).ShouldBe(1);
    (await postgresDbContext.AccountMergesDbSet.CountAsync()).ShouldBe(1);
  }

  public static async Task Concurrent_writes_do_not_strand_credentials_or_money()
  {
    if (EfFixture.ShouldSkip()) return;
    await using PostgresDbContext postgresDbContext = EfPrincipalStoreFactory.CreateContext();
    await using PostgresDbContext addPostgresDbContext = AnotherContext(postgresDbContext);
    await using PostgresDbContext creditPostgresDbContext = AnotherContext(postgresDbContext);
    await using PostgresDbContext debitPostgresDbContext = AnotherContext(postgresDbContext);
    EfPrincipalStore efPrincipalStore = new(postgresDbContext);
    EfCreditLedger efCreditLedger = new(postgresDbContext, System.TimeProvider.System);
    Principal sourcePrincipal = Principal.Create(PrincipalKind.Human);
    Principal targetPrincipal = Principal.Create(PrincipalKind.Human);
    await efPrincipalStore.AddPrincipalAsync(sourcePrincipal);
    await efPrincipalStore.AddPrincipalAsync(targetPrincipal);
    Credential credential = Credential.Create(sourcePrincipal.Id, CredentialType.Passkey, [1], [2]);
    await efPrincipalStore.AddCredentialAsync(credential);
    await efCreditLedger.CreditAsync(sourcePrincipal.Id, 10m, "initial");
    Credential lateCredential = Credential.Create(sourcePrincipal.Id, CredentialType.Passkey, [3], [4]);
    AccountMerger accountMerger = new(efPrincipalStore, new EfMergeBoundary(postgresDbContext), [new CreditMergeStep(efCreditLedger)]);

    static async Task<bool> AttemptAsync(Task task)
    {
      try
      {
        await task;
        return true;
      }
      catch (MergedAccountException)
      {
        return false;
      }
      catch (InvalidOperationException invalidOperationException) when (invalidOperationException.InnerException is MergedAccountException)
      {
        return false;
      }
    }

    Task<bool> add = AttemptAsync(new EfPrincipalStore(addPostgresDbContext).AddCredentialAsync(lateCredential));
    Task<bool> debit = AttemptAsync(new EfCreditLedger(debitPostgresDbContext, System.TimeProvider.System).DebitAsync(sourcePrincipal.Id, 2m, "purchase"));
    Task<decimal> credit = new EfCreditLedger(creditPostgresDbContext, System.TimeProvider.System).CreditAsync(sourcePrincipal.Id, 5m, "payment");
    await Task.WhenAll(add, debit, credit, accountMerger.MergeAsync(credential, targetPrincipal.Id, default));
    (await efCreditLedger.GetBalanceAsync(sourcePrincipal.Id)).ShouldBe(0m);
    (await efCreditLedger.GetBalanceAsync(targetPrincipal.Id)).ShouldBe(await debit ? 13m : 15m);
    (await efPrincipalStore.ListCredentialsAsync(sourcePrincipal.Id)).ShouldBeEmpty();
    (await efPrincipalStore.ListCredentialsAsync(targetPrincipal.Id)).Count.ShouldBe(await add ? 2 : 1);
  }

  public static async Task Link_collisions_preserve_only_the_winning_original_grant()
  {
    if (EfFixture.ShouldSkip()) return;
    await using PostgresDbContext postgresDbContext = EfPrincipalStoreFactory.CreateContext();
    EfPrincipalStore efPrincipalStore = new(postgresDbContext);
    EfPrincipalRoleStore efPrincipalRoleStore = new(postgresDbContext);
    EfAgentHumanLinkStore efAgentHumanLinkStore = new(postgresDbContext);
    EffectiveRolesResolver effectiveRolesResolver = new(efPrincipalRoleStore, Options.Create(new BootstrapAdministratorOptions()), efPrincipalStore);
    AgentLinkMergeStep agentLinkMergeStep = new(efAgentHumanLinkStore, effectiveRolesResolver, new EfRolePermissionStore(postgresDbContext));
    Principal sourcePrincipal = Principal.Create(PrincipalKind.Human);
    Principal targetPrincipal = Principal.Create(PrincipalKind.Human);
    await efPrincipalStore.AddPrincipalAsync(sourcePrincipal);
    await efPrincipalStore.AddPrincipalAsync(targetPrincipal);
    await efPrincipalRoleStore.SetRoleIdsAsync(sourcePrincipal.Id, [RoleIds.AdministratorRoleId]);
    DateTimeOffset now = DateTimeOffset.UtcNow;
    List<AgentHumanLinkId> winners = [];
    for (int left = 0; left <= 2; left++)
    {
      for (int right = 0; right <= 2; right++)
      {
        if (left == 0 && right == 0) continue;
        PrincipalId agentPrincipalId = PrincipalId.New();
        foreach ((int state, PrincipalId principalId) in new[] { (left, sourcePrincipal.Id), (right, targetPrincipal.Id) })
        {
          if (state == 0) continue;
          AgentHumanLink agentHumanLink = AgentHumanLink.Create(agentPrincipalId, principalId);
          if (state == 2)
          {
            agentHumanLink.Approve();
            agentHumanLink.SetGrant(false, ["unheld.permission"], null, now);
          }

          if (principalId == (left > right ? sourcePrincipal.Id : targetPrincipal.Id)) winners.Add(agentHumanLink.Id);
          await efAgentHumanLinkStore.AddAsync(agentHumanLink);
        }
      }
    }

    await agentLinkMergeStep.ApplyAsync(new MergeRequest("links", sourcePrincipal.Id, targetPrincipal.Id, CredentialId.New(), now), default);
    IReadOnlyList<AgentHumanLink> links = await efAgentHumanLinkStore.ListByPrincipalAsync(targetPrincipal.Id);
    AgentHumanLink[] open = [.. links.Where(agentHumanLink => agentHumanLink.AgentHumanLinkStatus is AgentHumanLinkStatus.Pending or AgentHumanLinkStatus.Approved)];
    open.Length.ShouldBe(8);
    foreach (AgentHumanLink agentHumanLink in open)
    {
      winners.ShouldContain(agentHumanLink.Id);
      agentHumanLink.HasGrant.ShouldBeFalse();
    }
  }

  public static async Task A_configured_administrator_follows_two_merges()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    InMemoryPrincipalRoleStore inMemoryPrincipalRoleStore = new();
    Principal firstPrincipal = Principal.Create(PrincipalKind.Human);
    Principal secondPrincipal = Principal.Create(PrincipalKind.Human);
    Principal thirdPrincipal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(firstPrincipal);
    await inMemoryPrincipalStore.AddPrincipalAsync(secondPrincipal);
    await inMemoryPrincipalStore.AddPrincipalAsync(thirdPrincipal);
    await inMemoryPrincipalStore.MergePrincipalAsync(firstPrincipal.Id, secondPrincipal.Id);
    await inMemoryPrincipalStore.MergePrincipalAsync(secondPrincipal.Id, thirdPrincipal.Id);
    BootstrapAdministratorOptions bootstrapAdministratorOptions = new() { BootstrapAdministratorPrincipalIds = [firstPrincipal.Id.Value.ToString()] };
    EffectiveRolesResolver effectiveRolesResolver = new(inMemoryPrincipalRoleStore, Options.Create(bootstrapAdministratorOptions), inMemoryPrincipalStore);
    (await effectiveRolesResolver.GetEffectiveRoleIdsAsync(thirdPrincipal.Id)).ShouldContain(RoleIds.AdministratorRoleId);
    (await effectiveRolesResolver.GetEffectiveRoleIdsAsync(secondPrincipal.Id)).ShouldNotContain(RoleIds.AdministratorRoleId);
    (await inMemoryPrincipalRoleStore.GetRoleIdsAsync(thirdPrincipal.Id)).ShouldBeEmpty();
  }

  public static async Task Existing_chat_key_wins_and_unreadable_source_is_discarded()
  {
    if (EfFixture.ShouldSkip()) return;
    await using PostgresDbContext postgresDbContext = EfPrincipalStoreFactory.CreateContext();
    EfProtectedSecretStore efProtectedSecretStore = new(postgresDbContext, new EphemeralDataProtectionProvider(),
      NullLogger<EfProtectedSecretStore>.Instance);
    ChatKeyMergeStep chatKeyMergeStep = new(efProtectedSecretStore);
    foreach (bool hasTarget in new[] { true, false })
    {
      PrincipalId sourcePrincipalId = PrincipalId.New();
      PrincipalId targetPrincipalId = PrincipalId.New();
      string source = UserChatTargetNames.NameFor(sourcePrincipalId);
      string target = UserChatTargetNames.NameFor(targetPrincipalId);
      DateTimeOffset now = DateTimeOffset.UtcNow;
      if (hasTarget)
      {
        await efProtectedSecretStore.SetAsync(target, UserChatTargetNames.PurposeFor(targetPrincipalId), "existing", "ting", targetPrincipalId, now, default);
      }

      EfProtectedSecretStore writerEfProtectedSecretStore = hasTarget ? efProtectedSecretStore
        : new EfProtectedSecretStore(postgresDbContext, new EphemeralDataProtectionProvider(), NullLogger<EfProtectedSecretStore>.Instance);
      await writerEfProtectedSecretStore.SetAsync(source, UserChatTargetNames.PurposeFor(sourcePrincipalId), "source", "urce", sourcePrincipalId, now, default);
      await chatKeyMergeStep.ApplyAsync(new MergeRequest("keys", sourcePrincipalId, targetPrincipalId, CredentialId.New(), now), default);
      (await efProtectedSecretStore.FindAsync(source, default)).ShouldBeNull();
      (await efProtectedSecretStore.UnprotectAsync(target, UserChatTargetNames.PurposeFor(targetPrincipalId), default)).ShouldBe(hasTarget ? "existing" : null);
    }
  }

  private sealed class FailFirstSaveInterceptor : SaveChangesInterceptor
  {
    public int Attempts { get; private set; }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
      DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
      if (++Attempts == 1) throw new TimeoutException("Transient save failure");
      return ValueTask.FromResult(result);
    }
  }

  public static async Task Feedback_retry_uses_original_version()
  {
    if (EfFixture.ShouldSkip()) return;
    await using PostgresDbContext postgresDbContext = EfPrincipalStoreFactory.CreateContext();
    EfFeedbackStore efFeedbackStore = new(postgresDbContext);
    PrincipalId principalId = PrincipalId.New();
    FeedbackItem feedbackItem = FeedbackItem.File(principalId, FeedbackKind.Complaint, "Title", "Body", DateTimeOffset.UtcNow);
    await efFeedbackStore.AddAsync(feedbackItem);
    FailFirstSaveInterceptor failFirstSaveInterceptor = new();
    await using PostgresDbContext retryPostgresDbContext = new(new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(postgresDbContext.Database.GetConnectionString(), PostgresRetryPolicy.Configure)
      .AddInterceptors(failFirstSaveInterceptor).Options);
    FeedbackItem editedFeedbackItem = (await efFeedbackStore.FindAsync(feedbackItem.Id))!;
    editedFeedbackItem.AddFilerReply(principalId, "Reply", DateTimeOffset.UtcNow);
    (await new EfFeedbackStore(retryPostgresDbContext).UpdateAsync(editedFeedbackItem)).ShouldBeTrue();
    failFirstSaveInterceptor.Attempts.ShouldBe(2);
    (await efFeedbackStore.FindAsync(feedbackItem.Id))!.Activity.Count.ShouldBe(1);
  }

  public static async Task Merge_conflicts_are_translated()
  {
    if (EfFixture.ShouldSkip()) return;
    await using PostgresDbContext postgresDbContext = EfPrincipalStoreFactory.CreateContext();
    EfPrincipalStore efPrincipalStore = new(postgresDbContext);
    Principal firstPrincipal = Principal.Create(PrincipalKind.Human);
    Principal secondPrincipal = Principal.Create(PrincipalKind.Human);
    await efPrincipalStore.AddPrincipalAsync(firstPrincipal);
    await efPrincipalStore.AddPrincipalAsync(secondPrincipal);
    await Should.ThrowAsync<ConcurrencyConflictException>(() => new EfMergeBoundary(postgresDbContext).RunAsync(
      new MergeRequest("conflict", firstPrincipal.Id, secondPrincipal.Id, CredentialId.New(), DateTimeOffset.UtcNow),
      () => throw new DbUpdateConcurrencyException(), default));
  }

  public static Task In_memory_successors_preserve_each_requested_id() =>
    VerifySuccessorsAsync(new InMemoryPrincipalStore());

  public static async Task Postgres_successors_preserve_each_requested_id()
  {
    if (EfFixture.ShouldSkip()) return;
    await using PostgresDbContext postgresDbContext = EfPrincipalStoreFactory.CreateContext();
    await VerifySuccessorsAsync(new EfPrincipalStore(postgresDbContext));
  }

  private static async Task VerifySuccessorsAsync(IPrincipalStore principalStore)
  {
    Principal firstPrincipal = Principal.Create(PrincipalKind.Human);
    Principal secondPrincipal = Principal.Create(PrincipalKind.Human);
    Principal thirdPrincipal = Principal.Create(PrincipalKind.Human);
    Principal unrelatedPrincipal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(firstPrincipal);
    await principalStore.AddPrincipalAsync(secondPrincipal);
    await principalStore.AddPrincipalAsync(thirdPrincipal);
    await principalStore.AddPrincipalAsync(unrelatedPrincipal);
    await principalStore.MergePrincipalAsync(firstPrincipal.Id, secondPrincipal.Id);
    await principalStore.MergePrincipalAsync(secondPrincipal.Id, thirdPrincipal.Id);
    IReadOnlyDictionary<PrincipalId, PrincipalId> survivors = await principalStore.ResolveSuccessorsAsync(
      [firstPrincipal.Id, unrelatedPrincipal.Id, secondPrincipal.Id, firstPrincipal.Id]);
    survivors.Count.ShouldBe(3);
    survivors[firstPrincipal.Id].ShouldBe(thirdPrincipal.Id);
    survivors[secondPrincipal.Id].ShouldBe(thirdPrincipal.Id);
    survivors[unrelatedPrincipal.Id].ShouldBe(unrelatedPrincipal.Id);
  }

  public static async Task Profile_fills_only_missing_values_and_removes_source_avatar()
  {
    if (EfFixture.ShouldSkip()) return;
    await using PostgresDbContext postgresDbContext = EfPrincipalStoreFactory.CreateContext();
    EfProfileStore efProfileStore = new(postgresDbContext);
    EfProfileAvatarStore efProfileAvatarStore = new(postgresDbContext);
    foreach (bool populated in new[] { true, false })
    {
      PrincipalId sourcePrincipalId = PrincipalId.New();
      PrincipalId targetPrincipalId = PrincipalId.New();
      var sourceProfileId = ProfileId.From(sourcePrincipalId.Value);
      var targetProfileId = ProfileId.From(targetPrincipalId.Value);
      Profile sourceProfile = Profile.Create(sourceProfileId, "Ada", "en-US", "US", "system");
      sourceProfile.SetEmail("ada@example.com");
      Profile targetProfile = Profile.Create(targetProfileId, populated ? "Grace" : "Member", "en-US", "US", "system");
      if (populated) targetProfile.SetEmail("grace@example.com");
      await efProfileStore.AddAsync(sourceProfile);
      await efProfileStore.AddAsync(targetProfile);
      DateTimeOffset now = DateTimeOffset.UtcNow;
      await efProfileAvatarStore.SaveAsync(new(sourceProfileId, "image/png", "source", [1], now));
      if (populated) await efProfileAvatarStore.SaveAsync(new(targetProfileId, "image/png", "target", [2], now));
      await new ProfileMergeStep(efProfileStore, efProfileAvatarStore).ApplyAsync(
        new MergeRequest("profile", sourcePrincipalId, targetPrincipalId, CredentialId.New(), now), default);
      Profile mergedProfile = (await efProfileStore.FindAsync(targetProfileId))!;
      mergedProfile.DisplayName.ShouldBe(populated ? "Grace" : "Ada");
      mergedProfile.Email.ShouldBe(populated ? "grace@example.com" : "ada@example.com");
      (await efProfileAvatarStore.GetHashAsync(targetProfileId)).ShouldBe(populated ? "target" : "source");
      (await efProfileAvatarStore.GetAsync(sourceProfileId)).ShouldBeNull();
    }
  }
}
