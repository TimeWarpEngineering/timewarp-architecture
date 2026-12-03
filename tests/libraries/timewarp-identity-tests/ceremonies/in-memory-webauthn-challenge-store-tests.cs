// ReSharper disable InconsistentNaming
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
    var store = new InMemoryWebAuthnChallengeStore();
    byte[] challenge = store.Issue(WebAuthnCeremonyType.Registration);

    store.TryConsume(WebAuthnCeremonyType.Registration, challenge).ShouldBeTrue();
    store.TryConsume(WebAuthnCeremonyType.Registration, challenge).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Unknown_challenge_returns_false()
  {
    var store = new InMemoryWebAuthnChallengeStore();
    byte[] neverIssued = RandomNumberGenerator.GetBytes(32);

    store.TryConsume(WebAuthnCeremonyType.Registration, neverIssued).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Wrong_ceremony_type_returns_false()
  {
    var store = new InMemoryWebAuthnChallengeStore();
    byte[] challenge = store.Issue(WebAuthnCeremonyType.Registration);

    store.TryConsume(WebAuthnCeremonyType.Authentication, challenge).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Distinct_issues_return_distinct_challenges()
  {
    var store = new InMemoryWebAuthnChallengeStore();
    byte[] a = store.Issue(WebAuthnCeremonyType.Registration);
    byte[] b = store.Issue(WebAuthnCeremonyType.Registration);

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
    var timeProvider = new ManualTimeProvider(DateTimeOffset.UtcNow);
    var store = new InMemoryWebAuthnChallengeStore(timeProvider, TimeSpan.FromMinutes(5));

    byte[] challenge = store.Issue(WebAuthnCeremonyType.Authentication);
    timeProvider.Advance(TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(1));

    store.TryConsume(WebAuthnCeremonyType.Authentication, challenge).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Not_yet_expired_challenge_is_consumable()
  {
    var timeProvider = new ManualTimeProvider(DateTimeOffset.UtcNow);
    var store = new InMemoryWebAuthnChallengeStore(timeProvider, TimeSpan.FromMinutes(5));

    byte[] challenge = store.Issue(WebAuthnCeremonyType.Authentication);
    timeProvider.Advance(TimeSpan.FromMinutes(4));

    store.TryConsume(WebAuthnCeremonyType.Authentication, challenge).ShouldBeTrue();
    return Task.CompletedTask;
  }
}

internal class CapEviction
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CapEviction>();

  public static Task Oldest_entry_is_evicted_when_at_capacity()
  {
    var timeProvider = new ManualTimeProvider(DateTimeOffset.UtcNow);
    var store = new InMemoryWebAuthnChallengeStore(timeProvider, TimeSpan.FromMinutes(5), maxEntries: 2);

    byte[] first = store.Issue(WebAuthnCeremonyType.Registration);
    timeProvider.Advance(TimeSpan.FromSeconds(1));
    byte[] second = store.Issue(WebAuthnCeremonyType.Registration);
    timeProvider.Advance(TimeSpan.FromSeconds(1));
    // Store is at capacity (2); this Issue evicts the oldest (first) before adding.
    byte[] third = store.Issue(WebAuthnCeremonyType.Registration);

    store.TryConsume(WebAuthnCeremonyType.Registration, first).ShouldBeFalse();
    store.TryConsume(WebAuthnCeremonyType.Registration, second).ShouldBeTrue();
    store.TryConsume(WebAuthnCeremonyType.Registration, third).ShouldBeTrue();
    return Task.CompletedTask;
  }
}

// Task 253: a registration start keeps its pre-allocated principal id WITH the challenge.
internal class Pending_Principal_Id
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Pending_Principal_Id>();

  public static Task Consume_returns_the_id_recorded_at_issue()
  {
    var store = new InMemoryWebAuthnChallengeStore();
    PrincipalId pending = PrincipalId.New();
    byte[] challenge = store.Issue(WebAuthnCeremonyType.Registration, pending);

    store.TryConsume(WebAuthnCeremonyType.Registration, challenge, out PrincipalId? consumed).ShouldBeTrue();
    consumed.ShouldBe(pending);
    return Task.CompletedTask;
  }

  public static Task Issue_without_id_consumes_with_null()
  {
    var store = new InMemoryWebAuthnChallengeStore();
    byte[] challenge = store.Issue(WebAuthnCeremonyType.Registration);

    store.TryConsume(WebAuthnCeremonyType.Registration, challenge, out PrincipalId? consumed).ShouldBeTrue();
    consumed.ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Is_one_time_and_gone_after_consume()
  {
    var store = new InMemoryWebAuthnChallengeStore();
    byte[] challenge = store.Issue(WebAuthnCeremonyType.Registration, PrincipalId.New());

    store.TryConsume(WebAuthnCeremonyType.Registration, challenge, out _).ShouldBeTrue();
    store.TryConsume(WebAuthnCeremonyType.Registration, challenge, out PrincipalId? replayed).ShouldBeFalse();
    replayed.ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Expired_challenge_yields_no_id()
  {
    var timeProvider = new ManualTimeProvider(DateTimeOffset.UtcNow);
    var store = new InMemoryWebAuthnChallengeStore(timeProvider, TimeSpan.FromMinutes(5));
    byte[] challenge = store.Issue(WebAuthnCeremonyType.Registration, PrincipalId.New());

    timeProvider.Advance(TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(1));

    store.TryConsume(WebAuthnCeremonyType.Registration, challenge, out PrincipalId? consumed).ShouldBeFalse();
    consumed.ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Wrong_ceremony_type_yields_no_id()
  {
    var store = new InMemoryWebAuthnChallengeStore();
    byte[] challenge = store.Issue(WebAuthnCeremonyType.Registration, PrincipalId.New());

    store.TryConsume(WebAuthnCeremonyType.Authentication, challenge, out PrincipalId? consumed).ShouldBeFalse();
    consumed.ShouldBeNull();
    return Task.CompletedTask;
  }
}
