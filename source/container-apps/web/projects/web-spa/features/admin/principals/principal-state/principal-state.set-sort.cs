#region Purpose
// SetSort action: change the column and direction the admin Principals list is ordered by.
#endregion

#region Design
// Pure state edit (task 328, the task 327 pattern). The grid's sort click lands here through the
// page, which then dispatches FetchPrincipals; the server sorts the whole list.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Principals;

partial class PrincipalState
{
  public static class SetSortActionSet
  {
    public sealed class Action : IBaseAction
    {
      public Action(PrincipalListSortColumn sortByPrincipalListSortColumn, bool sortDescending)
      {
        SortByPrincipalListSortColumn = sortByPrincipalListSortColumn;
        SortDescending = sortDescending;
      }

      public PrincipalListSortColumn SortByPrincipalListSortColumn { get; }
      public bool SortDescending { get; }
    }

    internal class Handler(IStore store) : BaseHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        PrincipalState.SortByPrincipalListSortColumn = action.SortByPrincipalListSortColumn;
        PrincipalState.SortDescending = action.SortDescending;
        return default;
      }
    }
  }
}
