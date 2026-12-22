#region Purpose
// An agent-key challenge is consumed once, expires, and evicts the oldest entry at capacity.
#endregion

namespace InMemoryAgentKeyChallengeStore_;

internal class Issue_And_TryConsume
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Issue_And_TryConsume>();

  public static Task Consume_is_one_time()
  {
    var inMemoryAgentKeyChallengeStore = new InMemoryAgentKeyChallengeStore();
    byte[] challenge = inMemoryAgentKeyChallengeStore.Issue(AgentKeyCeremonyType.Registration);

    inMemoryAgentKeyChallengeStore.TryConsume(AgentKeyCeremonyType.Registration, challenge).ShouldBeTrue();
    inMemoryAgentKeyChallengeStore.TryConsume(AgentKeyCeremonyType.Registration, challenge).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Unknown_challenge_returns_false()
  {
    var inMemoryAgentKeyChallengeStore = new InMemoryAgentKeyChallengeStore();
    byte[] neverIssued = RandomNumberGenerator.GetBytes(32);

    inMemoryAgentKeyChallengeStore.TryConsume(AgentKeyCeremonyType.Registration, neverIssued).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Wrong_ceremony_type_returns_false()
  {
    var inMemoryAgentKeyChallengeStore = new InMemoryAgentKeyChallengeStore();
    byte[] challenge = inMemoryAgentKeyChallengeStore.Issue(AgentKeyCeremonyType.Registration);

    inMemoryAgentKeyChallengeStore.TryConsume(AgentKeyCeremonyType.TokenIssuance, challenge).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Distinct_issues_return_distinct_challenges()
  {
    var inMemoryAgentKeyChallengeStore = new InMemoryAgentKeyChallengeStore();
    byte[] a = inMemoryAgentKeyChallengeStore.Issue(AgentKeyCeremonyType.Registration);
    byte[] b = inMemoryAgentKeyChallengeStore.Issue(AgentKeyCeremonyType.Registration);

    a.ShouldNotBe(b);
    return Task.CompletedTask;
  }
}

internal class Expiry
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Expiry>();

  public static Task Expired_challenge_is_not_consumable()
  {
    var manualTimeProvider = new ManualTimeProvider(DateTimeOffset.UtcNow);
    var inMemoryAgentKeyChallengeStore = new InMemoryAgentKeyChallengeStore(manualTimeProvider, TimeSpan.FromMinutes(5));

    byte[] challenge = inMemoryAgentKeyChallengeStore.Issue(AgentKeyCeremonyType.TokenIssuance);
    manualTimeProvider.Advance(TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(1));

    inMemoryAgentKeyChallengeStore.TryConsume(AgentKeyCeremonyType.TokenIssuance, challenge).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Not_yet_expired_challenge_is_consumable()
  {
    var manualTimeProvider = new ManualTimeProvider(DateTimeOffset.UtcNow);
    var inMemoryAgentKeyChallengeStore = new InMemoryAgentKeyChallengeStore(manualTimeProvider, TimeSpan.FromMinutes(5));

    byte[] challenge = inMemoryAgentKeyChallengeStore.Issue(AgentKeyCeremonyType.TokenIssuance);
    manualTimeProvider.Advance(TimeSpan.FromMinutes(4));

    inMemoryAgentKeyChallengeStore.TryConsume(AgentKeyCeremonyType.TokenIssuance, challenge).ShouldBeTrue();
    return Task.CompletedTask;
  }
}

internal class CapEviction
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CapEviction>();

  public static Task Oldest_entry_is_evicted_when_at_capacity()
  {
    var manualTimeProvider = new ManualTimeProvider(DateTimeOffset.UtcNow);
    var inMemoryAgentKeyChallengeStore = new InMemoryAgentKeyChallengeStore(manualTimeProvider, TimeSpan.FromMinutes(5), maxEntries: 2);

    byte[] first = inMemoryAgentKeyChallengeStore.Issue(AgentKeyCeremonyType.Registration);
    manualTimeProvider.Advance(TimeSpan.FromSeconds(1));
    byte[] second = inMemoryAgentKeyChallengeStore.Issue(AgentKeyCeremonyType.Registration);
    manualTimeProvider.Advance(TimeSpan.FromSeconds(1));
    byte[] third = inMemoryAgentKeyChallengeStore.Issue(AgentKeyCeremonyType.Registration);

    inMemoryAgentKeyChallengeStore.TryConsume(AgentKeyCeremonyType.Registration, first).ShouldBeFalse();
    inMemoryAgentKeyChallengeStore.TryConsume(AgentKeyCeremonyType.Registration, second).ShouldBeTrue();
    inMemoryAgentKeyChallengeStore.TryConsume(AgentKeyCeremonyType.Registration, third).ShouldBeTrue();
    return Task.CompletedTask;
  }
}
