#region Purpose
// Pauses non-secret draft writes, flushes them before the leave question, and restores a match.
#endregion

#region Design
// Task 544. A keystroke calls NoteAsync. A dirty snapshot waits for Pause and is one
// SaveDraft action, so session storage is not written on each character. The same JSON
// does not restart the wait. A clean snapshot drops a stored draft immediately. FlushAsync
// is what the location listener awaits before it opens the leave question. DiscardAsync
// cancels a pending pause and waits until an in-flight write finishes; sign-out and a
// principal change call it before the clear action. RestoreAsync copies nothing itself.
// It returns draft JSON when the current principal and the server baseline both match,
// and it dispatches DropDraft when the baseline moved. An empty principal is not a draft
// owner: signed out, or cleared and not yet adopted again. NoteAsync does not queue a
// save for that id. beforeunload cannot await the post-processor, so a refresh can still
// lose the tail of the pause.
// RestoreAsync: Draft JSON to copy onto the working object when the principal and baselineJson
// still match. An unavailable session defers that decision without dropping the draft.
// While deferred, retry on the next render before noting the form as clean.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public sealed class FormDraftSession : IDisposable
{
  public static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(400);

  internal string? DocumentOrganizationId { get; set; }

  private readonly IStore Store;
  private readonly TimeProvider ClockTimeProvider;
  private readonly AuthenticationStateProvider AuthenticationStateProvider;
  private readonly ILogger<FormDraftSession> Logger;
  private readonly Dictionary<string, Pending> Waiting = new(StringComparer.Ordinal);
  private readonly SemaphoreSlim GateSemaphoreSlim = new(1, 1);
  private CancellationTokenSource? DelayCancellationTokenSource;
  private ClaimsPrincipal CurrentUserClaimsPrincipal = new(new ClaimsIdentity());
  private int Generation;
  private int Disposed;

  public FormDraftSession
  (
    IStore store,
    TimeProvider clockTimeProvider,
    AuthenticationStateProvider authenticationStateProvider,
    ILogger<FormDraftSession> logger
  )
  {
    ArgumentNullException.ThrowIfNull(store);
    ArgumentNullException.ThrowIfNull(clockTimeProvider);
    ArgumentNullException.ThrowIfNull(authenticationStateProvider);
    ArgumentNullException.ThrowIfNull(logger);
    Store = store;
    ClockTimeProvider = clockTimeProvider;
    AuthenticationStateProvider = authenticationStateProvider;
    Logger = logger;
    AuthenticationStateProvider.AuthenticationStateChanged += RememberPrincipal;
  }

  private void RememberPrincipal(Task<AuthenticationState> task)
  {
    if (!task.IsCompletedSuccessfully || task.Result is IdentitySessionAuthenticationStateProvider.UnavailableAuthenticationState)
    {
      return;
    }

    CurrentUserClaimsPrincipal = task.Result.User;
  }

  public async Task NoteAsync(string form, string baselineJson, string draftJson)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(form);
    form = FormDraftState.StorageKey(form, DocumentOrganizationId);
    ArgumentNullException.ThrowIfNull(baselineJson);
    ArgumentNullException.ThrowIfNull(draftJson);
    if (Volatile.Read(ref Disposed) != 0 || FormDraftState.IsSecretForm(form))
    {
      return;
    }

    await Store.WaitForInitializationAsync<FormDraftState>();
    string principalId = Store.GetState<FormDraftState>().PrincipalId;
    if (string.IsNullOrEmpty(principalId))
    {
      return;
    }

    bool clean = string.Equals(draftJson, baselineJson, StringComparison.Ordinal);
    bool drop = false;
    await GateSemaphoreSlim.WaitAsync();
    try
    {
      if (Volatile.Read(ref Disposed) != 0)
      {
        return;
      }

      FormDraftState formDraftState = Store.GetState<FormDraftState>();
      bool stored = formDraftState.Drafts.ContainsKey(form);
      if (clean)
      {
        Waiting.Remove(form);
        if (Waiting.Count == 0)
        {
          CancelDelay();
        }

        drop = stored;
      }
      else if (stored
        && formDraftState.Drafts.TryGetValue(form, out FormDraftEntry? formDraftEntry)
        && string.Equals(formDraftEntry.DraftJson, draftJson, StringComparison.Ordinal)
        && string.Equals(formDraftEntry.BaselineJson, baselineJson, StringComparison.Ordinal)
        && string.Equals(formDraftState.PrincipalId, principalId, StringComparison.Ordinal)
        && !Waiting.ContainsKey(form))
      {
        return;
      }
      else if (Waiting.TryGetValue(form, out Pending? existingPending)
        && string.Equals(existingPending.DraftJson, draftJson, StringComparison.Ordinal)
        && string.Equals(existingPending.BaselineJson, baselineJson, StringComparison.Ordinal)
        && string.Equals(existingPending.PrincipalId, principalId, StringComparison.Ordinal))
      {
        return;
      }
      else
      {
        Waiting[form] = new Pending(principalId, baselineJson, draftJson, Volatile.Read(ref Generation));
        RestartDelay();
      }
    }
    finally
    {
      GateSemaphoreSlim.Release();
    }

    if (drop)
    {
      await Store.GetState<FormDraftState>().DropDraft(form);
    }
  }

  public async Task FlushAsync(CancellationToken cancellationToken = default)
  {
    if (Volatile.Read(ref Disposed) != 0)
    {
      return;
    }

    CancelDelay();
    await Store.WaitForInitializationAsync<FormDraftState>();
    await GateSemaphoreSlim.WaitAsync(cancellationToken);
    try
    {
      await PublishAsync(cancellationToken);
    }
    finally
    {
      GateSemaphoreSlim.Release();
    }
  }

  public async Task DiscardAsync()
  {
    Interlocked.Increment(ref Generation);
    CancelDelay();
    await GateSemaphoreSlim.WaitAsync();
    try
    {
      Waiting.Clear();
    }
    finally
    {
      GateSemaphoreSlim.Release();
    }
  }

  public async Task<(bool Deferred, string? Draft)> RestoreAsync(string form, string baselineJson)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(form);
    form = FormDraftState.StorageKey(form, DocumentOrganizationId);
    ArgumentNullException.ThrowIfNull(baselineJson);
    if (FormDraftState.IsSecretForm(form))
    {
      return (false, null);
    }

    await Store.WaitForInitializationAsync<FormDraftState>();
    AuthenticationState authenticationState = await AuthenticationStateProvider.GetAuthenticationStateAsync();
    if (authenticationState is IdentitySessionAuthenticationStateProvider.UnavailableAuthenticationState)
    {
      return (true, null);
    }

    CurrentUserClaimsPrincipal = authenticationState.User;
    string principalId = AskReferenceState.PrincipalIdOf(CurrentUserClaimsPrincipal);
    FormDraftState formDraftState = Store.GetState<FormDraftState>();
    if (!formDraftState.Drafts.TryGetValue(form, out FormDraftEntry? formDraftEntry))
    {
      return (false, null);
    }

    if (!string.Equals(formDraftState.PrincipalId, principalId, StringComparison.Ordinal)
      || !string.Equals(formDraftEntry.BaselineJson, baselineJson, StringComparison.Ordinal))
    {
      await formDraftState.DropDraft(form);
      return (false, null);
    }

    if (string.Equals(formDraftEntry.DraftJson, baselineJson, StringComparison.Ordinal))
    {
      await formDraftState.DropDraft(form);
      return (false, null);
    }

    return (false, formDraftEntry.DraftJson);
  }

  public void Dispose()
  {
    if (Interlocked.Exchange(ref Disposed, 1) != 0)
    {
      return;
    }

    Interlocked.Increment(ref Generation);
    AuthenticationStateProvider.AuthenticationStateChanged -= RememberPrincipal;
    CancellationTokenSource? delayCancellationTokenSource = DelayCancellationTokenSource;
    DelayCancellationTokenSource = null;
    if (delayCancellationTokenSource is not null)
    {
      delayCancellationTokenSource.Cancel();
      delayCancellationTokenSource.Dispose();
    }

    GateSemaphoreSlim.Dispose();
  }

  private void RestartDelay()
  {
    CancelDelay();
    CancellationTokenSource cancellationTokenSource = new();
    DelayCancellationTokenSource = cancellationTokenSource;
    _ = WaitAsync(cancellationTokenSource);
  }

  private async Task WaitAsync(CancellationTokenSource cancellationTokenSource)
  {
    try
    {
      await Task.Delay(Pause, ClockTimeProvider, cancellationTokenSource.Token);
      if (Volatile.Read(ref Disposed) != 0 || cancellationTokenSource.IsCancellationRequested)
      {
        return;
      }

      if (ReferenceEquals(DelayCancellationTokenSource, cancellationTokenSource))
      {
        DelayCancellationTokenSource = null;
        cancellationTokenSource.Dispose();
      }

      await FlushAsync(CancellationToken.None);
    }
    catch (OperationCanceledException)
    {
    }
    catch (ObjectDisposedException)
    {
    }
    catch (Exception exception)
    {
      Logger.LogDebug(exception, "Paused form-draft save did not complete.");
    }
    finally
    {
      if (ReferenceEquals(DelayCancellationTokenSource, cancellationTokenSource))
      {
        DelayCancellationTokenSource = null;
        cancellationTokenSource.Dispose();
      }
    }
  }

  private async Task PublishAsync(CancellationToken cancellationToken)
  {
    KeyValuePair<string, Pending>[] batch = Waiting.ToArray();
    Waiting.Clear();
    foreach (KeyValuePair<string, Pending> keyValuePair in batch)
    {
      cancellationToken.ThrowIfCancellationRequested();
      Pending pending = keyValuePair.Value;
      if (pending.Generation != Volatile.Read(ref Generation))
      {
        return;
      }

      FormDraftState formDraftState = Store.GetState<FormDraftState>();
      if (!string.Equals(formDraftState.PrincipalId, pending.PrincipalId, StringComparison.Ordinal))
      {
        continue;
      }

      await formDraftState.SaveDraft
      (
        keyValuePair.Key,
        pending.PrincipalId,
        pending.DraftJson,
        pending.BaselineJson,
        cancellationToken
      );
    }
  }

  private void CancelDelay()
  {
    if (DelayCancellationTokenSource is null)
    {
      return;
    }

    CancellationTokenSource cancellationTokenSource = DelayCancellationTokenSource;
    DelayCancellationTokenSource = null;
    cancellationTokenSource.Cancel();
  }

  private sealed record Pending(string PrincipalId, string BaselineJson, string DraftJson, int Generation);
}
