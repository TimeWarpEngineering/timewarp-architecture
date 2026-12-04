#region Purpose
// Value-equal wrapper over ImmutableArray<T> so incremental generator models that hold lists still cache.
#endregion

#region Design
// ImmutableArray<T> compares by reference, so a record holding one is never equal across runs and every
// downstream step reruns. This struct compares element by element with EqualityComparer<T>.Default. A default
// (uninitialized) array is treated as empty. Kept minimal: the contract-state generator is the only user.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal readonly struct EquatableArray<T> : IEquatable<EquatableArray<T>>, IEnumerable<T>
  where T : IEquatable<T>
{
  private readonly ImmutableArray<T> Items;

  public EquatableArray(IEnumerable<T> items)
  {
    Items = items.ToImmutableArray();
  }

  public int Count => Items.IsDefault ? 0 : Items.Length;

  public T this[int index] => Items[index];

  public bool Equals(EquatableArray<T> other) =>
    AsArray().SequenceEqual(other.AsArray());

  public override bool Equals(object? obj) => obj is EquatableArray<T> otherEquatableArray && Equals(otherEquatableArray);

  public override int GetHashCode()
  {
    int hash = 17;
    foreach (T item in AsArray())
    {
      hash = unchecked((hash * 31) + EqualityComparer<T>.Default.GetHashCode(item));
    }

    return hash;
  }

  public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)AsArray()).GetEnumerator();

  IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

  private ImmutableArray<T> AsArray() => Items.IsDefault ? ImmutableArray<T>.Empty : Items;

  public static bool operator ==(EquatableArray<T> leftEquatableArray, EquatableArray<T> rightEquatableArray) => leftEquatableArray.Equals(rightEquatableArray);

  public static bool operator !=(EquatableArray<T> leftEquatableArray, EquatableArray<T> rightEquatableArray) => !leftEquatableArray.Equals(rightEquatableArray);
}
