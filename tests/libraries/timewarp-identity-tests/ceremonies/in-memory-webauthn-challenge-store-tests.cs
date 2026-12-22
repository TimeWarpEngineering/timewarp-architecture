#region Purpose
// A WebAuthn challenge is consumed once, expires, evicts the oldest entry at capacity, and can
// carry a pending principal id.
#endregion

namespace InMemoryWebAuthnChallengeStore_;

internal sealed class ManualTimeProvider : TimeProvider
{
  private DateTimeOffset Now;

  public ManualTimeProvider(DateTimeOffset start)
  {
    Now = start;
  }

  public override DateTimeOffset GetUtcNow() => Now;

  public void Advance(TimeSpan delta) => Now += delta;
}

internal class Issue_And_TryConsume
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Issue_And_TryConsume>();

  public static Task Consume_is_one_time()
  {
    var inMemoryWebAuthnChallengeStore = new InMemoryWebAuthnChallengeStore();
    byte[] challenge = inMemoryWebAuthnChallengeStore.Issue(WebAuthnCeremonyType.Registration);

    inMemoryWebAuthnChallengeStore.TryConsume(WebAuthnCeremonyType.Registration, challenge).ShouldBeTrue();
    inMemoryWebAuthnChallengeStore.TryConsume(WebAuthnCeremonyType.Registration, challenge).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Unknown_challenge_returns_false()
  {
    var inMemoryWebAuthnChallengeStore = new InMemoryWebAuthnChallengeStore();
    byte[] neverIssued = RandomNumberGenerator.GetBytes(32);

    inMemoryWebAuthnChallengeStore.TryConsume(WebAuthnCeremonyType.Registration, neverIssued).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Wrong_ceremony_type_returns_false()
  {
    var inMemoryWebAuthnChallengeStore = new InMemoryWebAuthnChallengeStore();
    byte[] challenge = inMemoryWebAuthnChallengeStore.Issue(WebAuthnCeremonyType.Registration);

    inMemoryWebAuthnChallengeStore.TryConsume(WebAuthnCeremonyType.Authentication, challenge).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Distinct_issues_return_distinct_challenges()
  {
    var inMemoryWebAuthnChallengeStore = new InMemoryWebAuthnChallengeStore();
    byte[] a = inMemoryWebAuthnChallengeStore.Issue(WebAuthnCeremonyType.Registration);
    byte[] b = inMemoryWebAuthnChallengeStore.Issue(WebAuthnCeremonyType.Registration);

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
    var inMemoryWebAuthnChallengeStore = new InMemoryWebAuthnChallengeStore(manualTimeProvider, TimeSpan.FromMinutes(5));

    byte[] challenge = inMemoryWebAuthnChallengeStore.Issue(WebAuthnCeremonyType.Authentication);
    manualTimeProvider.Advance(TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(1));

    inMemoryWebAuthnChallengeStore.TryConsume(WebAuthnCeremonyType.Authentication, challenge).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Not_yet_expired_challenge_is_consumable()
  {
    var manualTimeProvider = new ManualTimeProvider(DateTimeOffset.UtcNow);
    var inMemoryWebAuthnChallengeStore = new InMemoryWebAuthnChallengeStore(manualTimeProvider, TimeSpan.FromMinutes(5));

    byte[] challenge = inMemoryWebAuthnChallengeStore.Issue(WebAuthnCeremonyType.Authentication);
    manualTimeProvider.Advance(TimeSpan.FromMinutes(4));

    inMemoryWebAuthnChallengeStore.TryConsume(WebAuthnCeremonyType.Authentication, challenge).ShouldBeTrue();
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
    var inMemoryWebAuthnChallengeStore = new InMemoryWebAuthnChallengeStore(manualTimeProvider, TimeSpan.FromMinutes(5), maxEntries: 2);

    byte[] first = inMemoryWebAuthnChallengeStore.Issue(WebAuthnCeremonyType.Registration);
    manualTimeProvider.Advance(TimeSpan.FromSeconds(1));
    byte[] second = inMemoryWebAuthnChallengeStore.Issue(WebAuthnCeremonyType.Registration);
    manualTimeProvider.Advance(TimeSpan.FromSeconds(1));
    byte[] third = inMemoryWebAuthnChallengeStore.Issue(WebAuthnCeremonyType.Registration);

    inMemoryWebAuthnChallengeStore.TryConsume(WebAuthnCeremonyType.Registration, first).ShouldBeFalse();
    inMemoryWebAuthnChallengeStore.TryConsume(WebAuthnCeremonyType.Registration, second).ShouldBeTrue();
    inMemoryWebAuthnChallengeStore.TryConsume(WebAuthnCeremonyType.Registration, third).ShouldBeTrue();
    return Task.CompletedTask;
  }
}

internal class Pending_Principal_Id
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Pending_Principal_Id>();

  public static Task Consume_returns_the_id_recorded_at_issue()
  {
    var inMemoryWebAuthnChallengeStore = new InMemoryWebAuthnChallengeStore();
    PrincipalId pendingPrincipalId = PrincipalId.New();
    byte[] challenge = inMemoryWebAuthnChallengeStore.Issue(WebAuthnCeremonyType.Registration, pendingPrincipalId);

    inMemoryWebAuthnChallengeStore.TryConsume(WebAuthnCeremonyType.Registration, challenge, out PrincipalId? consumedPrincipalId).ShouldBeTrue();
    consumedPrincipalId.ShouldBe(pendingPrincipalId);
    return Task.CompletedTask;
  }

  public static Task Issue_without_id_consumes_with_null()
  {
    var inMemoryWebAuthnChallengeStore = new InMemoryWebAuthnChallengeStore();
    byte[] challenge = inMemoryWebAuthnChallengeStore.Issue(WebAuthnCeremonyType.Registration);

    inMemoryWebAuthnChallengeStore.TryConsume(WebAuthnCeremonyType.Registration, challenge, out PrincipalId? consumedPrincipalId).ShouldBeTrue();
    consumedPrincipalId.ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Is_one_time_and_gone_after_consume()
  {
    var inMemoryWebAuthnChallengeStore = new InMemoryWebAuthnChallengeStore();
    byte[] challenge = inMemoryWebAuthnChallengeStore.Issue(WebAuthnCeremonyType.Registration, PrincipalId.New());

    inMemoryWebAuthnChallengeStore.TryConsume(WebAuthnCeremonyType.Registration, challenge, out _).ShouldBeTrue();
    inMemoryWebAuthnChallengeStore.TryConsume(WebAuthnCeremonyType.Registration, challenge, out PrincipalId? replayedPrincipalId).ShouldBeFalse();
    replayedPrincipalId.ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Expired_challenge_yields_no_id()
  {
    var manualTimeProvider = new ManualTimeProvider(DateTimeOffset.UtcNow);
    var inMemoryWebAuthnChallengeStore = new InMemoryWebAuthnChallengeStore(manualTimeProvider, TimeSpan.FromMinutes(5));
    byte[] challenge = inMemoryWebAuthnChallengeStore.Issue(WebAuthnCeremonyType.Registration, PrincipalId.New());

    manualTimeProvider.Advance(TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(1));

    inMemoryWebAuthnChallengeStore.TryConsume(WebAuthnCeremonyType.Registration, challenge, out PrincipalId? consumedPrincipalId).ShouldBeFalse();
    consumedPrincipalId.ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Wrong_ceremony_type_yields_no_id()
  {
    var inMemoryWebAuthnChallengeStore = new InMemoryWebAuthnChallengeStore();
    byte[] challenge = inMemoryWebAuthnChallengeStore.Issue(WebAuthnCeremonyType.Registration, PrincipalId.New());

    inMemoryWebAuthnChallengeStore.TryConsume(WebAuthnCeremonyType.Authentication, challenge, out PrincipalId? consumedPrincipalId).ShouldBeFalse();
    consumedPrincipalId.ShouldBeNull();
    return Task.CompletedTask;
  }
}
