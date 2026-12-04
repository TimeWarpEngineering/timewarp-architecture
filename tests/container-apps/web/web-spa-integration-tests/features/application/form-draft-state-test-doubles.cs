#region Purpose
// In-memory session storage and a sign-out script for the FormDraftState suite.
#endregion

#region Design
// MemorySessionStorage is the ISessionStorageService the post-processor writes.
// OnWrite, when set, runs once before the next string write and then clears. The overlap
// test holds DropDraft there. PostWatchingJsRuntime records that store at the SignOut
// export, which is the browser POST. Each InvokeAsync overload keeps its body inline.
// A call out of that method is reported as JS interop.
#endregion

namespace FormDraftState_;

using ChangedEventArgs = Blazored.SessionStorage.ChangedEventArgs;
using ChangingEventArgs = Blazored.SessionStorage.ChangingEventArgs;

internal sealed class MemorySessionStorage : ISessionStorageService
{
  private readonly Dictionary<string, string> Items = new(StringComparer.Ordinal);

  public event EventHandler<ChangingEventArgs>? Changing
  {
    add { }
    remove { }
  }

  public event EventHandler<ChangedEventArgs>? Changed;

  public Func<Task>? OnWrite { get; set; }

  public string Read(string key) => Items.TryGetValue(key, out string? value) ? value : "";

  public ValueTask<string> GetItemAsStringAsync(string key, CancellationToken cancellationToken = default)
  {
    _ = cancellationToken;
    return ValueTask.FromResult(Read(key));
  }

  public async ValueTask SetItemAsStringAsync(string key, string data, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    Func<Task>? onWrite = OnWrite;
    if (onWrite is not null)
    {
      OnWrite = null;
      await onWrite().ConfigureAwait(true);
    }

    Items[key] = data;
    Changed?.Invoke(this, new ChangedEventArgs());
  }

  public ValueTask ClearAsync(CancellationToken cancellationToken = default)
  {
    _ = cancellationToken;
    Items.Clear();
    return ValueTask.CompletedTask;
  }

  public ValueTask<bool> ContainKeyAsync(string key, CancellationToken cancellationToken = default)
  {
    _ = cancellationToken;
    return ValueTask.FromResult(Items.ContainsKey(key));
  }

  public ValueTask<T> GetItemAsync<T>(string key, CancellationToken cancellationToken = default)
  {
    _ = key;
    _ = cancellationToken;
    return ValueTask.FromResult(default(T)!);
  }

  public ValueTask<string> KeyAsync(int index, CancellationToken cancellationToken = default)
  {
    _ = cancellationToken;
    return ValueTask.FromResult(Items.Keys.ElementAtOrDefault(index) ?? "");
  }

  public ValueTask<IEnumerable<string>> KeysAsync(CancellationToken cancellationToken = default)
  {
    _ = cancellationToken;
    return ValueTask.FromResult<IEnumerable<string>>(Items.Keys.ToArray());
  }

  public ValueTask<int> LengthAsync(CancellationToken cancellationToken = default)
  {
    _ = cancellationToken;
    return ValueTask.FromResult(Items.Count);
  }

  public ValueTask RemoveItemAsync(string key, CancellationToken cancellationToken = default)
  {
    _ = cancellationToken;
    Items.Remove(key);
    return ValueTask.CompletedTask;
  }

  public ValueTask RemoveItemsAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default)
  {
    _ = cancellationToken;
    foreach (string key in keys)
    {
      Items.Remove(key);
    }

    return ValueTask.CompletedTask;
  }

  public ValueTask SetItemAsync<T>(string key, T data, CancellationToken cancellationToken = default)
  {
    _ = key;
    _ = data;
    _ = cancellationToken;
    return ValueTask.CompletedTask;
  }
}

internal sealed class PostWatchingJsRuntime : IJSRuntime, IJSObjectReference
{
  private readonly MemorySessionStorage MemorySessionStorage;
  private readonly string Key;

  public PostWatchingJsRuntime(MemorySessionStorage memorySessionStorage, string key)
  {
    MemorySessionStorage = memorySessionStorage;
    Key = key;
  }

  public string? AtPost { get; private set; }

  public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
  {
    _ = args;
    if (identifier == "import")
    {
      return ValueTask.FromResult((TValue)(object)this);
    }

    if (identifier == SignOutJsModule.ExportName)
    {
      AtPost = MemorySessionStorage.Read(Key);
    }

    return ValueTask.FromResult(default(TValue)!);
  }

  public ValueTask<TValue> InvokeAsync<TValue>
  (
    string identifier,
    CancellationToken cancellationToken,
    object?[]? args
  )
  {
    cancellationToken.ThrowIfCancellationRequested();
    _ = args;
    if (identifier == "import")
    {
      return ValueTask.FromResult((TValue)(object)this);
    }

    if (identifier == SignOutJsModule.ExportName)
    {
      AtPost = MemorySessionStorage.Read(Key);
    }

    return ValueTask.FromResult(default(TValue)!);
  }

  public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
