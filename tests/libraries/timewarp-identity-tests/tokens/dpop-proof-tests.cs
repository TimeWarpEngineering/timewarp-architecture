#region Purpose
// Unit tests for RFC 9449 DPoP create/validate: binding, replay, clock skew, and ath.
#endregion

#region Design
// These tests drive DPoPProof directly with AgentKeyPair and InMemoryDpopReplayStore so clock
// skew and replay do not need a host. HTTP 401 coverage lives in agent-protected-endpoint-tests.
#endregion

namespace DPoPProof_;

internal class Validate
{
  private const string AccessToken = "access-token-value";
  private const string Htu = "https://example.test/api/identity/agent/me";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Validate>();

  public static Task Happy_path_round_trip_succeeds()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    string proof = DPoPProof.Create(agentKeyPair, "GET", Htu, AccessToken);
    var inMemoryDpopReplayStore = new InMemoryDpopReplayStore();

    DPoPValidationResult dPoPValidationResult = DPoPProof.Validate(
      proof,
      "GET",
      Htu,
      AccessToken,
      agentKeyPair.PublicEcP256Jwk.Thumbprint,
      inMemoryDpopReplayStore);

    dPoPValidationResult.IsValid.ShouldBeTrue();
    dPoPValidationResult.DPoPProofFailureReason.ShouldBe(DPoPProofFailureReason.None);
    return Task.CompletedTask;
  }

  public static Task Missing_proof_fails()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    DPoPValidationResult dPoPValidationResult = DPoPProof.Validate(
      null,
      "GET",
      Htu,
      "token",
      agentKeyPair.PublicEcP256Jwk.Thumbprint,
      new InMemoryDpopReplayStore());

    dPoPValidationResult.IsValid.ShouldBeFalse();
    dPoPValidationResult.DPoPProofFailureReason.ShouldBe(DPoPProofFailureReason.Missing);
    return Task.CompletedTask;
  }

  public static Task Proof_from_another_key_fails_confirmation()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    using AgentKeyPair otherAgentKeyPair = AgentKeyPair.Generate();
    string proof = DPoPProof.Create(otherAgentKeyPair, "GET", Htu, AccessToken);

    DPoPValidationResult dPoPValidationResult = DPoPProof.Validate(
      proof,
      "GET",
      Htu,
      AccessToken,
      agentKeyPair.PublicEcP256Jwk.Thumbprint,
      new InMemoryDpopReplayStore());

    dPoPValidationResult.IsValid.ShouldBeFalse();
    dPoPValidationResult.DPoPProofFailureReason.ShouldBe(DPoPProofFailureReason.ConfirmationMismatch);
    return Task.CompletedTask;
  }

  public static Task Replayed_jti_fails()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    string proof = DPoPProof.Create(agentKeyPair, "GET", Htu, AccessToken, jti: "fixed-jti");
    var inMemoryDpopReplayStore = new InMemoryDpopReplayStore();

    DPoPProof.Validate(proof, "GET", Htu, AccessToken, agentKeyPair.PublicEcP256Jwk.Thumbprint, inMemoryDpopReplayStore)
      .IsValid.ShouldBeTrue();
    DPoPValidationResult replayDPoPValidationResult = DPoPProof.Validate(
      proof,
      "GET",
      Htu,
      AccessToken,
      agentKeyPair.PublicEcP256Jwk.Thumbprint,
      inMemoryDpopReplayStore);

    replayDPoPValidationResult.IsValid.ShouldBeFalse();
    replayDPoPValidationResult.DPoPProofFailureReason.ShouldBe(DPoPProofFailureReason.Replay);
    return Task.CompletedTask;
  }

  public static Task Stale_iat_fails()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    var manualTimeProvider = new ManualTimeProvider(DateTimeOffset.UnixEpoch.AddDays(1));
    string proof = DPoPProof.Create(agentKeyPair, "GET", Htu, AccessToken, manualTimeProvider);
    manualTimeProvider.Advance(DPoPProof.MaxAge + DPoPProof.ClockSkew + TimeSpan.FromSeconds(1));

    DPoPValidationResult dPoPValidationResult = DPoPProof.Validate(
      proof,
      "GET",
      Htu,
      AccessToken,
      agentKeyPair.PublicEcP256Jwk.Thumbprint,
      new InMemoryDpopReplayStore(),
      manualTimeProvider);

    dPoPValidationResult.IsValid.ShouldBeFalse();
    dPoPValidationResult.DPoPProofFailureReason.ShouldBe(DPoPProofFailureReason.Stale);
    return Task.CompletedTask;
  }

  public static Task Future_iat_beyond_skew_fails()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    var issuedAtManualTimeProvider = new ManualTimeProvider(DateTimeOffset.UnixEpoch.AddDays(1));
    string proof = DPoPProof.Create(agentKeyPair, "GET", Htu, AccessToken, issuedAtManualTimeProvider);
    var nowManualTimeProvider = new ManualTimeProvider(DateTimeOffset.UnixEpoch.AddDays(1) - DPoPProof.ClockSkew - TimeSpan.FromSeconds(1));

    DPoPValidationResult dPoPValidationResult = DPoPProof.Validate(
      proof,
      "GET",
      Htu,
      AccessToken,
      agentKeyPair.PublicEcP256Jwk.Thumbprint,
      new InMemoryDpopReplayStore(),
      nowManualTimeProvider);

    dPoPValidationResult.IsValid.ShouldBeFalse();
    dPoPValidationResult.DPoPProofFailureReason.ShouldBe(DPoPProofFailureReason.Stale);
    return Task.CompletedTask;
  }

  public static Task Wrong_method_fails()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    string proof = DPoPProof.Create(agentKeyPair, "GET", Htu, AccessToken);

    DPoPValidationResult dPoPValidationResult = DPoPProof.Validate(
      proof,
      "POST",
      Htu,
      AccessToken,
      agentKeyPair.PublicEcP256Jwk.Thumbprint,
      new InMemoryDpopReplayStore());

    dPoPValidationResult.IsValid.ShouldBeFalse();
    dPoPValidationResult.DPoPProofFailureReason.ShouldBe(DPoPProofFailureReason.MethodMismatch);
    return Task.CompletedTask;
  }

  public static Task Method_compare_is_case_sensitive()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    string proof = DPoPProof.Create(agentKeyPair, "GET", Htu, AccessToken);

    DPoPValidationResult dPoPValidationResult = DPoPProof.Validate(
      proof,
      "get",
      Htu,
      AccessToken,
      agentKeyPair.PublicEcP256Jwk.Thumbprint,
      new InMemoryDpopReplayStore());

    dPoPValidationResult.IsValid.ShouldBeFalse();
    dPoPValidationResult.DPoPProofFailureReason.ShouldBe(DPoPProofFailureReason.MethodMismatch);
    return Task.CompletedTask;
  }

  public static Task Ath_mismatch_fails()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    string proof = DPoPProof.Create(agentKeyPair, "GET", Htu, "token-a");

    DPoPValidationResult dPoPValidationResult = DPoPProof.Validate(
      proof,
      "GET",
      Htu,
      "token-b",
      agentKeyPair.PublicEcP256Jwk.Thumbprint,
      new InMemoryDpopReplayStore());

    dPoPValidationResult.IsValid.ShouldBeFalse();
    dPoPValidationResult.DPoPProofFailureReason.ShouldBe(DPoPProofFailureReason.AccessTokenHashMismatch);
    return Task.CompletedTask;
  }

  public static Task Thumbprint_is_rfc7638_canonical()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    EcP256Jwk.TryFromSpki(agentKeyPair.ExportSubjectPublicKeyInfo(), out EcP256Jwk? fromSpkiEcP256Jwk).ShouldBeTrue();
    fromSpkiEcP256Jwk.ShouldNotBeNull();
    fromSpkiEcP256Jwk.Thumbprint.ShouldBe(agentKeyPair.PublicEcP256Jwk.Thumbprint);
    fromSpkiEcP256Jwk.Thumbprint.Length.ShouldBeGreaterThan(0);
    return Task.CompletedTask;
  }
}

internal class Replay_Store
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Replay_Store>();

  public static Task Expired_jti_is_pruned_after_the_prune_interval()
  {
    var manualTimeProvider = new ManualTimeProvider(DateTimeOffset.UnixEpoch.AddDays(1));
    var inMemoryDpopReplayStore = new InMemoryDpopReplayStore(manualTimeProvider);
    DateTimeOffset expiresAt = manualTimeProvider.GetUtcNow() + TimeSpan.FromSeconds(5);

    inMemoryDpopReplayStore.TryAccept("jti-a", expiresAt).ShouldBeTrue();
    inMemoryDpopReplayStore.TryAccept("jti-a", expiresAt).ShouldBeFalse();

    manualTimeProvider.Advance(InMemoryDpopReplayStore.PruneInterval + TimeSpan.FromSeconds(1));
    inMemoryDpopReplayStore.TryAccept("jti-a", manualTimeProvider.GetUtcNow() + TimeSpan.FromSeconds(5)).ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task Full_store_keeps_the_newest_jti()
  {
    var manualTimeProvider = new ManualTimeProvider(DateTimeOffset.UnixEpoch.AddDays(1));
    var inMemoryDpopReplayStore = new InMemoryDpopReplayStore(manualTimeProvider, maxEntries: 2);
    DateTimeOffset now = manualTimeProvider.GetUtcNow();

    inMemoryDpopReplayStore.TryAccept("jti-soon", now + TimeSpan.FromSeconds(10)).ShouldBeTrue();
    inMemoryDpopReplayStore.TryAccept("jti-late", now + TimeSpan.FromSeconds(60)).ShouldBeTrue();
    inMemoryDpopReplayStore.TryAccept("jti-new", now + TimeSpan.FromSeconds(90)).ShouldBeTrue();

    inMemoryDpopReplayStore.TryAccept("jti-new", now + TimeSpan.FromSeconds(90)).ShouldBeFalse();
    return Task.CompletedTask;
  }
}
