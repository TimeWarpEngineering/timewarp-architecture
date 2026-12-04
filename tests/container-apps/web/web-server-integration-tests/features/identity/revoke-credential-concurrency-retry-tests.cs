#region Purpose
// Handler-seam unit tests for RevokeCredential.Handler's bounded catch-reGet-retry loop
// over ConcurrencyConflictException.
#endregion

#region Design
// Deliberately NOT an HTTP integration test (unlike the rest of this features/identity folder) — no
// WebTestServerApplication, no real host. A genuine HTTP-level concurrency conflict is
// non-deterministic (it depends on winning an actual race between two in-flight requests), so this
// drives the handler directly against a fake IPrincipalStore decorator that FORCES
// UpdateCredentialAsync to throw ConcurrencyConflictException a controlled number of times before
// delegating to a real InMemoryPrincipalStore — the only way to deterministically exercise "retry
// once then succeed" vs. "retry MaxAttempts times then give up" in a test.
// ThrowingUpdateCredentialStore wraps a real InMemoryPrincipalStore for every OTHER member (List/Get/
// Add all behave normally) and only intercepts UpdateCredentialAsync — this keeps the fake honest:
// the handler's own last-credential / already-revoked / not-found checks all still run against real
// store state, only the concurrency-conflict PATH is synthetic.
// The handler alias: RevokeCredential exists on the contract and on the application partial.
// Importing the application namespace would make the bare name ambiguous, so the using names the handler type.
#endregion

namespace RevokeCredentialConcurrencyRetry_;

using RevokeCredential = TimeWarp.Architecture.Features.Identity.RevokeCredential;
using RevokeCredentialHandler = TimeWarp.Architecture.Features.Identity.Application.RevokeCredential.Handler;

internal class Returns_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Returns_>();

  public static async Task Ok_After_One_Stale_Retry()
  {
    var innerInMemoryPrincipalStore = new InMemoryPrincipalStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await innerInMemoryPrincipalStore.AddPrincipalAsync(principal);

    Credential targetCredential = Credential.Create(principal.Id, CredentialType.Passkey, [1], [1]);
    Credential siblingCredential = Credential.Create(principal.Id, CredentialType.Passkey, [2], [2]);
    await innerInMemoryPrincipalStore.AddCredentialAsync(targetCredential);
    await innerInMemoryPrincipalStore.AddCredentialAsync(siblingCredential);

    var throwingUpdateCredentialStore = new ThrowingUpdateCredentialStore(innerInMemoryPrincipalStore, throwCount: 1);
    var handler = new RevokeCredentialHandler(throwingUpdateCredentialStore, new FixedPrincipalAccessor(principal.Id));

    OneOf<RevokeCredential.Response, SharedProblemDetails> result = await handler.Handle
    (
      new RevokeCredential.Command { CredentialId = targetCredential.Id.Value },
      CancellationToken.None
    );

    result.IsT0.ShouldBeTrue("A single stale-version conflict should be absorbed by the retry loop, not surfaced to the caller.");
    throwingUpdateCredentialStore.UpdateCredentialAttempts.ShouldBe(2);

    Credential? reloadedCredential = await innerInMemoryPrincipalStore.GetCredentialAsync(targetCredential.Id);
    reloadedCredential.ShouldNotBeNull();
    reloadedCredential.IsRevoked.ShouldBeTrue();
  }

  public static async Task TooMuchContention_After_MaxAttempts_Exhausted()
  {
    var innerInMemoryPrincipalStore = new InMemoryPrincipalStore();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await innerInMemoryPrincipalStore.AddPrincipalAsync(principal);

    Credential targetCredential = Credential.Create(principal.Id, CredentialType.Passkey, [1], [1]);
    Credential siblingCredential = Credential.Create(principal.Id, CredentialType.Passkey, [2], [2]);
    await innerInMemoryPrincipalStore.AddCredentialAsync(targetCredential);
    await innerInMemoryPrincipalStore.AddCredentialAsync(siblingCredential);

    var throwingUpdateCredentialStore = new ThrowingUpdateCredentialStore(innerInMemoryPrincipalStore, throwCount: int.MaxValue);
    var handler = new RevokeCredentialHandler(throwingUpdateCredentialStore, new FixedPrincipalAccessor(principal.Id));

    OneOf<RevokeCredential.Response, SharedProblemDetails> result = await handler.Handle
    (
      new RevokeCredential.Command { CredentialId = targetCredential.Id.Value },
      CancellationToken.None
    );

    result.IsT1.ShouldBeTrue("Sustained contention should surface as a rejection, not hang or silently succeed.");
    result.AsT1.Status.ShouldBe(409);
    throwingUpdateCredentialStore.UpdateCredentialAttempts.ShouldBe(3);

    Credential? reloadedCredential = await innerInMemoryPrincipalStore.GetCredentialAsync(targetCredential.Id);
    reloadedCredential.ShouldNotBeNull();
    reloadedCredential.IsRevoked.ShouldBeFalse("Every attempt failed to persist — the credential must remain active in the store.");
  }

  private sealed class FixedPrincipalAccessor : ICurrentPrincipalAccessor
  {
    private readonly PrincipalId PrincipalId;

    public FixedPrincipalAccessor(PrincipalId principalId)
    {
      PrincipalId = principalId;
    }

    public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
      Task.FromResult<PrincipalId?>(PrincipalId);
  }

  private sealed class ThrowingUpdateCredentialStore : IPrincipalStore
  {
    private readonly IPrincipalStore InnerPrincipalStore;
    private int ThrowCount;

    public ThrowingUpdateCredentialStore(IPrincipalStore innerPrincipalStore, int throwCount)
    {
      InnerPrincipalStore = innerPrincipalStore;
      ThrowCount = throwCount;
    }

    public int UpdateCredentialAttempts { get; private set; }

    public Task AddPrincipalAsync(Principal principal, CancellationToken cancellationToken = default) =>
      InnerPrincipalStore.AddPrincipalAsync(principal, cancellationToken);

    public Task<Principal?> GetPrincipalAsync(PrincipalId principalId, CancellationToken cancellationToken = default) =>
      InnerPrincipalStore.GetPrincipalAsync(principalId, cancellationToken);

    public Task UpdatePrincipalAsync(Principal principal, CancellationToken cancellationToken = default) =>
      InnerPrincipalStore.UpdatePrincipalAsync(principal, cancellationToken);

    public Task<IReadOnlyList<Principal>> ListPrincipalsAsync(CancellationToken cancellationToken = default) =>
      InnerPrincipalStore.ListPrincipalsAsync(cancellationToken);

    public Task AddCredentialAsync(Credential credential, CancellationToken cancellationToken = default) =>
      InnerPrincipalStore.AddCredentialAsync(credential, cancellationToken);

    public Task<Credential?> GetCredentialAsync(CredentialId credentialId, CancellationToken cancellationToken = default) =>
      InnerPrincipalStore.GetCredentialAsync(credentialId, cancellationToken);

    public Task<Credential?> FindCredentialByHandleAsync(CredentialType credentialType, byte[] handle, CancellationToken cancellationToken = default) =>
      InnerPrincipalStore.FindCredentialByHandleAsync(credentialType, handle, cancellationToken);

    public Task<IReadOnlyList<Credential>> ListCredentialsAsync(PrincipalId principalId, bool includeRevoked = false, CancellationToken cancellationToken = default) =>
      InnerPrincipalStore.ListCredentialsAsync(principalId, includeRevoked, cancellationToken);

    public async Task UpdateCredentialAsync(Credential credential, CancellationToken cancellationToken = default)
    {
      UpdateCredentialAttempts++;

      if (ThrowCount > 0)
      {
        ThrowCount--;
        throw new ConcurrencyConflictException(typeof(Credential), credential.Id.ToString(), credential.Version, credential.Version + 1);
      }

      await InnerPrincipalStore.UpdateCredentialAsync(credential, cancellationToken);
    }

    public Task MergePrincipalAsync(
      PrincipalId sourcePrincipalId,
      PrincipalId targetPrincipalId,
      CancellationToken cancellationToken = default) =>
      InnerPrincipalStore.MergePrincipalAsync(sourcePrincipalId, targetPrincipalId, cancellationToken);
  }
}
