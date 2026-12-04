#region Purpose
// ChooseType: pick a resource type and list its items (first search, no debounce).
#endregion

#region Design
// Handle: only a type the user was offered, one already in Types, can be searched.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class AskReferenceState
{
  public static class ChooseTypeActionSet
  {
    public sealed class Action : IBaseAction
    {
      public string Prefix { get; }

      public Action(string prefix)
      {
        Prefix = prefix;
      }
    }

    internal sealed class Handler
    (
      IStore store,
      IWebServerApiService webServerApiService
    ) : BaseHandler<Action>(store)
    {
      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        ResourceReferenceTypeRow? resourceReferenceTypeRow = null;
        foreach (ResourceReferenceTypeRow typeResourceReferenceTypeRow in AskReferenceState.Types)
        {
          if (string.Equals(typeResourceReferenceTypeRow.Prefix, action.Prefix, StringComparison.Ordinal))
          {
            resourceReferenceTypeRow = typeResourceReferenceTypeRow;
          }
        }

        if (!AskReferenceState.IsOpen || resourceReferenceTypeRow is null)
        {
          return;
        }

        AskReferenceState.SelectedResourceReferenceTypeRow = resourceReferenceTypeRow;
        AskReferenceState.Items = [];
        AskReferenceState.HasMore = false;
        AskReferenceState.HighlightedIndex = -1;
        int generation = AskReferenceState.BeginSearch("");
        await SearchAsync(() => AskReferenceState, webServerApiService, generation, TimeSpan.Zero, cancellationToken);
      }
    }
  }
}
