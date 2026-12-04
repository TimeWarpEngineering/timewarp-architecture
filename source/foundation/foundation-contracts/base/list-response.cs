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
// TotalCount and Items publish their Description attributes on each derived list response.
#endregion

namespace TimeWarp.Foundation.Features;

public abstract class ListResponse<T>
{
  public static readonly ListResponse<T> OtherEmptyListResponse = EmptyListResponse<T>.InstanceEmptyListResponse;

  [System.ComponentModel.Description("Gets the total number of items available. This count reflects the total number of items that match the criteria from the data source, not just the number of items in the Items array. Useful for client-side pagination controls.")]
  public int TotalCount { get; }

  [System.ComponentModel.Description("Gets an array of items of type T. These items represent a subset of data typically corresponding to a specific page or request. This array is intended to be immutable to maintain the integrity and predictability of the response.")]
  public T[] Items { get; }

  protected ListResponse(int totalCount, T[] items)
  {
    TotalCount = Guard.Against.Negative(totalCount);
    Items = Guard.Against.Null(items);
  }

  private class EmptyListResponse<_> : ListResponse<_>
  {
    public static readonly EmptyListResponse<_> InstanceEmptyListResponse = new();
    private EmptyListResponse() : base(0, Array.Empty<_>()) { }
  }
}
