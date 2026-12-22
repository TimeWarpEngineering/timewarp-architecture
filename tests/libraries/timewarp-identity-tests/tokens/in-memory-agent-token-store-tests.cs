#region Purpose
// An in-memory agent token round-trips its claims, stays valid until expiry, and evicts the oldest
// entry at capacity.
#endregion

#region Design
// Scopes_are_copied_not_aliased: Mutate the caller's own list after Issue.
// Validate_does_not_consume_the_token: Unlike the one-time challenge stores, a token authenticates every request for its whole lifetime — Validate must be repeatable.
#endregion

namespace InMemoryAgentTokenStore_;

internal class Issue_And_Validate
{
  private const string ConfirmationThumbprint = "test-jkt-thumbprint";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Issue_And_Validate>();

  public static Task Round_trips_principal_id_credential_id_and_scopes()
  {
    var inMemoryAgentTokenStore = new InMemoryAgentTokenStore();
    PrincipalId principalId = PrincipalId.New();
    CredentialId credentialId = CredentialId.New();
    string[] scopes = [AgentScopes.IdentityRead];

    string token = inMemoryAgentTokenStore.Issue(principalId, credentialId, scopes, TimeSpan.FromMinutes(15), ConfirmationThumbprint);
    AgentTokenGrant? agentTokenGrant = inMemoryAgentTokenStore.Validate(token);

    agentTokenGrant.ShouldNotBeNull();
    agentTokenGrant.PrincipalId.ShouldBe(principalId);
    agentTokenGrant.CredentialId.ShouldBe(credentialId);
    agentTokenGrant.Scopes.ShouldBe(scopes);
    agentTokenGrant.ConfirmationThumbprint.ShouldBe(ConfirmationThumbprint);
    return Task.CompletedTask;
  }

  public static Task Scopes_are_copied_not_aliased()
  {
    var inMemoryAgentTokenStore = new InMemoryAgentTokenStore();
    List<string> scopes = [AgentScopes.IdentityRead];

    string token = inMemoryAgentTokenStore.Issue(PrincipalId.New(), CredentialId.New(), scopes, TimeSpan.FromMinutes(15), ConfirmationThumbprint);
    scopes.Add(AgentScopes.DemoInvoke);

    AgentTokenGrant? agentTokenGrant = inMemoryAgentTokenStore.Validate(token);
    agentTokenGrant.ShouldNotBeNull();
    agentTokenGrant.Scopes.Count.ShouldBe(1);
    agentTokenGrant.Scopes.ShouldBe([AgentScopes.IdentityRead]);
    return Task.CompletedTask;
  }

  public static Task Unknown_token_returns_null()
  {
    var inMemoryAgentTokenStore = new InMemoryAgentTokenStore();

    inMemoryAgentTokenStore.Validate("never-issued-token").ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Garbage_token_returns_null_without_throwing()
  {
    var inMemoryAgentTokenStore = new InMemoryAgentTokenStore();

    inMemoryAgentTokenStore.Validate("!!!not-even-base64url!!!").ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Empty_token_returns_null_without_throwing()
  {
    var inMemoryAgentTokenStore = new InMemoryAgentTokenStore();

    inMemoryAgentTokenStore.Validate("").ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Distinct_issues_return_distinct_tokens()
  {
    var inMemoryAgentTokenStore = new InMemoryAgentTokenStore();
    string first = inMemoryAgentTokenStore.Issue(PrincipalId.New(), CredentialId.New(), [AgentScopes.IdentityRead], TimeSpan.FromMinutes(15), ConfirmationThumbprint);
    string second = inMemoryAgentTokenStore.Issue(PrincipalId.New(), CredentialId.New(), [AgentScopes.IdentityRead], TimeSpan.FromMinutes(15), ConfirmationThumbprint);

    first.ShouldNotBe(second);
    return Task.CompletedTask;
  }
}

internal class Expiry
{
  private const string ConfirmationThumbprint = "test-jkt-thumbprint";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Expiry>();

  public static Task Expired_token_is_not_valid()
  {
    var manualTimeProvider = new ManualTimeProvider(DateTimeOffset.UtcNow);
    var inMemoryAgentTokenStore = new InMemoryAgentTokenStore(manualTimeProvider);

    string token = inMemoryAgentTokenStore.Issue(PrincipalId.New(), CredentialId.New(), [AgentScopes.IdentityRead], TimeSpan.FromMinutes(15), ConfirmationThumbprint);
    manualTimeProvider.Advance(TimeSpan.FromMinutes(15) + TimeSpan.FromSeconds(1));

    inMemoryAgentTokenStore.Validate(token).ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Not_yet_expired_token_is_valid()
  {
    var manualTimeProvider = new ManualTimeProvider(DateTimeOffset.UtcNow);
    var inMemoryAgentTokenStore = new InMemoryAgentTokenStore(manualTimeProvider);

    string token = inMemoryAgentTokenStore.Issue(PrincipalId.New(), CredentialId.New(), [AgentScopes.IdentityRead], TimeSpan.FromMinutes(15), ConfirmationThumbprint);
    manualTimeProvider.Advance(TimeSpan.FromMinutes(14));

    inMemoryAgentTokenStore.Validate(token).ShouldNotBeNull();
    return Task.CompletedTask;
  }

  public static Task Validate_does_not_consume_the_token()
  {
    var inMemoryAgentTokenStore = new InMemoryAgentTokenStore();
    string token = inMemoryAgentTokenStore.Issue(PrincipalId.New(), CredentialId.New(), [AgentScopes.IdentityRead], TimeSpan.FromMinutes(15), ConfirmationThumbprint);

    inMemoryAgentTokenStore.Validate(token).ShouldNotBeNull();
    inMemoryAgentTokenStore.Validate(token).ShouldNotBeNull();
    return Task.CompletedTask;
  }
}

internal class CapEviction
{
  private const string ConfirmationThumbprint = "test-jkt-thumbprint";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CapEviction>();

  public static Task Oldest_entry_is_evicted_when_at_capacity()
  {
    var manualTimeProvider = new ManualTimeProvider(DateTimeOffset.UtcNow);
    var inMemoryAgentTokenStore = new InMemoryAgentTokenStore(manualTimeProvider, maxEntries: 2);

    string first = inMemoryAgentTokenStore.Issue(PrincipalId.New(), CredentialId.New(), [AgentScopes.IdentityRead], TimeSpan.FromMinutes(15), ConfirmationThumbprint);
    manualTimeProvider.Advance(TimeSpan.FromSeconds(1));
    string second = inMemoryAgentTokenStore.Issue(PrincipalId.New(), CredentialId.New(), [AgentScopes.IdentityRead], TimeSpan.FromMinutes(15), ConfirmationThumbprint);
    manualTimeProvider.Advance(TimeSpan.FromSeconds(1));
    string third = inMemoryAgentTokenStore.Issue(PrincipalId.New(), CredentialId.New(), [AgentScopes.IdentityRead], TimeSpan.FromMinutes(15), ConfirmationThumbprint);

    inMemoryAgentTokenStore.Validate(first).ShouldBeNull();
    inMemoryAgentTokenStore.Validate(second).ShouldNotBeNull();
    inMemoryAgentTokenStore.Validate(third).ShouldNotBeNull();
    return Task.CompletedTask;
  }
}
