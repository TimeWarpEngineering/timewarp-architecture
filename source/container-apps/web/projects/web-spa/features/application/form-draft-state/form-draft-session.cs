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
#endregion

namespace TimeWarp.Architecture.Features.Applications;

using Microsoft.AspNetCore.Components.Authorization;

/// <summary>Pause, flush, and restore for <see cref="FormDraftState"/>.</summary>
public sealed class FormDraftSession : IDisposable
{
  /// <summary>How long a dirty snapshot waits before it is dispatched.</summary>
  public static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(400);

  private readonly IStore Store;
  private readonly TimeProvider Clock;
  private readonly AuthenticationStateProvider Authentication;
  private readonly ILogger<FormDraftSession> Logger;
  private readonly Dictionary<string, Pending> Waiting = new(StringComparer.Ordinal);
  private readonly SemaphoreSlim Gate = new(1, 1);
  private CancellationTokenSource? Delay;
  private ClaimsPrincipal CurrentUser = new(new ClaimsIdentity());
  private int Generation;
  private int Disposed;

  public FormDraftSession
  (
    IStore store,
    TimeProvider clock,
    AuthenticationStateProvider authentication,
    ILogger<FormDraftSession> logger
  )
  {
    ArgumentNullException.ThrowIfNull(store);
    ArgumentNullException.ThrowIfNull(clock);
    ArgumentNullException.ThrowIfNull(authentication);
    ArgumentNullException.ThrowIfNull(logger);
    Store = store;
    Clock = clock;
    Authentication = authentication;
    Logger = logger;
    Authentication.AuthenticationStateChanged += RememberPrincipal;
  }

  private void RememberPrincipal(Task<AuthenticationState> task)
  {
    if (!task.IsCompletedSuccessfully)
    {
      return;
    }

    CurrentUser = task.Result.User;
  }

  /// <summary>
  /// Remembers <paramref name="draftJson"/> for <paramref name="form"/>. A clean snapshot
  /// drops a stored draft now. A dirty one is dispatched after <see cref="Pause"/>.
  /// </summary>
  public async Task NoteAsync(string form, string baselineJson, string draftJson)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(form);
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
    await Gate.WaitAsync();
    try
    {
      if (Volatile.Read(ref Disposed) != 0)
      {
        return;
      }

      FormDraftState state = Store.GetState<FormDraftState>();
      bool stored = state.Drafts.ContainsKey(form);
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
        && state.Drafts.TryGetValue(form, out FormDraftEntry? entry)
        && string.Equals(entry.DraftJson, draftJson, StringComparison.Ordinal)
        && string.Equals(entry.BaselineJson, baselineJson, StringComparison.Ordinal)
        && string.Equals(state.PrincipalId, principalId, StringComparison.Ordinal)
        && !Waiting.ContainsKey(form))
      {
        return;
      }
      else if (Waiting.TryGetValue(form, out Pending? existing)
        && string.Equals(existing.DraftJson, draftJson, StringComparison.Ordinal)
        && string.Equals(existing.BaselineJson, baselineJson, StringComparison.Ordinal)
        && string.Equals(existing.PrincipalId, principalId, StringComparison.Ordinal))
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
      Gate.Release();
    }

    if (drop)
    {
      await Store.GetState<FormDraftState>().DropDraft(form);
    }
  }

  /// <summary>Dispatches every paused snapshot now.</summary>
  public async Task FlushAsync(CancellationToken cancellationToken = default)
  {
    if (Volatile.Read(ref Disposed) != 0)
    {
      return;
    }

    CancelDelay();
    await Store.WaitForInitializationAsync<FormDraftState>();
    await Gate.WaitAsync(cancellationToken);
    try
    {
      await PublishAsync(cancellationToken);
    }
    finally
    {
      Gate.Release();
    }
  }

  /// <summary>Drops paused snapshots and waits until an in-flight write has finished.</summary>
  public async Task DiscardAsync()
  {
    Interlocked.Increment(ref Generation);
    CancelDelay();
    await Gate.WaitAsync();
    try
    {
      Waiting.Clear();
    }
    finally
    {
      Gate.Release();
    }
  }

  /// <summary>
  /// Draft JSON to copy onto the working object when the principal and
  /// <paramref name="baselineJson"/> still match. Dispatches a drop when they do not.
  /// </summary>
  public async Task<string?> RestoreAsync(string form, string baselineJson)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(form);
    ArgumentNullException.ThrowIfNull(baselineJson);
    if (FormDraftState.IsSecretForm(form))
    {
      return null;
    }

    await Store.WaitForInitializationAsync<FormDraftState>();
    AuthenticationState authentication = await Authentication.GetAuthenticationStateAsync();
    CurrentUser = authentication.User;
    string principalId = AskReferenceState.PrincipalIdOf(CurrentUser);
    FormDraftState state = Store.GetState<FormDraftState>();
    if (!state.Drafts.TryGetValue(form, out FormDraftEntry? entry))
    {
      return null;
    }

    if (!string.Equals(state.PrincipalId, principalId, StringComparison.Ordinal)
      || !string.Equals(entry.BaselineJson, baselineJson, StringComparison.Ordinal))
    {
      await state.DropDraft(form);
      return null;
    }

    if (string.Equals(entry.DraftJson, baselineJson, StringComparison.Ordinal))
    {
      await state.DropDraft(form);
      return null;
    }

    return entry.DraftJson;
  }

  public void Dispose()
  {
    if (Interlocked.Exchange(ref Disposed, 1) != 0)
    {
      return;
    }

    Interlocked.Increment(ref Generation);
    Authentication.AuthenticationStateChanged -= RememberPrincipal;
    CancellationTokenSource? delay = Delay;
    Delay = null;
    if (delay is not null)
    {
      delay.Cancel();
      delay.Dispose();
    }

    Gate.Dispose();
  }

  private void RestartDelay()
  {
    CancelDelay();
    CancellationTokenSource source = new();
    Delay = source;
    _ = WaitAsync(source);
  }

  private async Task WaitAsync(CancellationTokenSource source)
  {
    try
    {
      await Task.Delay(Pause, Clock, source.Token);
      if (Volatile.Read(ref Disposed) != 0 || source.IsCancellationRequested)
      {
        return;
      }

      if (ReferenceEquals(Delay, source))
      {
        Delay = null;
        source.Dispose();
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
      if (ReferenceEquals(Delay, source))
      {
        Delay = null;
        source.Dispose();
      }
    }
  }

  private async Task PublishAsync(CancellationToken cancellationToken)
  {
    KeyValuePair<string, Pending>[] batch = Waiting.ToArray();
    Waiting.Clear();
    foreach (KeyValuePair<string, Pending> pair in batch)
    {
      cancellationToken.ThrowIfCancellationRequested();
      Pending pending = pair.Value;
      if (pending.Generation != Volatile.Read(ref Generation))
      {
        return;
      }

      FormDraftState state = Store.GetState<FormDraftState>();
      if (!string.Equals(state.PrincipalId, pending.PrincipalId, StringComparison.Ordinal))
      {
        continue;
      }

      await state.SaveDraft
      (
        pair.Key,
        pending.PrincipalId,
        pending.DraftJson,
        pending.BaselineJson,
        cancellationToken
      );
    }
  }

  private void CancelDelay()
  {
    if (Delay is null)
    {
      return;
    }

    CancellationTokenSource source = Delay;
    Delay = null;
    source.Cancel();
  }

  private sealed record Pending(string PrincipalId, string BaselineJson, string DraftJson, int Generation);
}
