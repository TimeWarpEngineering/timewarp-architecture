#region Purpose
// Base shape for paginated list responses: one page of items plus the source's total count.
#endregion

#region Design
// TotalCount is separate from Items.Length so pagination UIs can render page controls from a
// single request. A list handler that pages declares its own paging members on its Query.
// Abstract with a protected constructor: each feature derives a named response type (required
// for endpoint-centric contracts and serialization) rather than sharing a generic one.
// Empty is a per-T immutable singleton so handlers return "no results" without allocating;
// guard clauses make invalid states (null items, negative count) unrepresentable.
// Items is an array of T. It cannot be null and is treated as immutable once set.
#endregion

namespace TimeWarp.Foundation.Features;

public abstract class ListResponse<T>
{
  public static readonly ListResponse<T> Empty = EmptyListResponse<T>.Instance;

  public int TotalCount { get; }

  public T[] Items { get; }

  protected ListResponse(int totalCount, T[] items)
  {
    TotalCount = Guard.Against.Negative(totalCount);
    Items = Guard.Against.Null(items);
  }

  private class EmptyListResponse<_> : ListResponse<_>
  {
    public static readonly EmptyListResponse<_> Instance = new();
    private EmptyListResponse() : base(0, Array.Empty<_>()) { }
  }
}
