#region Purpose
// Ask @ reference picker state: permitted resource types, the chosen type's search, the highlight,
// and the references chosen in the current conversation.
#endregion

#region Design
// Task 345. Typing @ in the Ask composer opens the picker (Open): the type list is every
// generated ResourceReferenceRegistry type the user may list. Filter narrows the type list by
// prefix or name, or, once a type is chosen, searches that type's list query as the user, with a
// short debounce (SearchDelay). Every search bumps SearchGeneration and a result is applied only
// if its generation is still current, so a slow answer never overwrites a newer term.
// ChooseType runs the first search at once; Back returns to the type list; Choose records the
// item in Chosen and closes. Chosen is per conversation: it is kept with the ConversationGeneration
// it was chosen in, and a reference from an older generation is dropped on the next Choose and
// ignored by page_context. Types and Chosen also belong to the signed-in principal: SessionChanged
// (dispatched by AuthenticationStateListener) clears them and closes the picker when the principal
// changes, so one user's labels never reach the next. Rows are strings only (ResourceReferenceTypeRow, ResourceReferenceItem)
// so the state clones without delegates. Inserting the token at the caret is the component's
// presentational JS; handlers do not touch the DOM.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

[StateAccess]
public sealed partial class AskReferenceState : State<AskReferenceState>
{
  public static readonly TimeSpan SearchDelay = TimeSpan.FromMilliseconds(200);

  public const int ChosenCap = 20;

  public bool IsOpen { get; private set; }

  public IReadOnlyList<ResourceReferenceTypeRow> Types { get; private set; } = [];

  public ResourceReferenceTypeRow? SelectedResourceReferenceTypeRow { get; private set; }

  public string Term { get; private set; } = "";

  public IReadOnlyList<ResourceReferenceItem> Items { get; private set; } = [];

  public bool HasMore { get; private set; }

  public bool IsSearching { get; private set; }

  public string? Problem { get; private set; }

  public int HighlightedIndex { get; private set; } = -1;

  public int SearchGeneration { get; private set; }

  public IReadOnlyList<ResourceReferenceItem> Chosen { get; private set; } = [];

  public int ChosenGeneration { get; private set; }

  public IReadOnlyList<ResourceReferenceTypeRow> VisibleTypes =>
    SelectedResourceReferenceTypeRow is not null ? [] : MatchTypes(Types, Term);

  public int RowCount => SelectedResourceReferenceTypeRow is null ? VisibleTypes.Count : Items.Count;

  public ResourceReferenceTypeRow? HighlightedResourceReferenceTypeRow =>
    SelectedResourceReferenceTypeRow is null && HighlightedIndex >= 0 && HighlightedIndex < VisibleTypes.Count
      ? VisibleTypes[HighlightedIndex]
      : null;

  public ResourceReferenceItem? HighlightedResourceReferenceItem =>
    SelectedResourceReferenceTypeRow is not null && HighlightedIndex >= 0 && HighlightedIndex < Items.Count
      ? Items[HighlightedIndex]
      : null;

  public IReadOnlyList<ResourceReferenceItem> ChosenFor(int conversationGeneration) =>
    ChosenGeneration == conversationGeneration ? Chosen : [];

  public AskReferenceState() { }

  public override void Initialize()
  {
    IsOpen = false;
    Types = [];
    Chosen = [];
    ChosenGeneration = 0;
    SearchGeneration = 0;
    SessionPrincipalId = "";
    ResetPicker();
  }

  public static IReadOnlyList<ResourceReferenceTypeRow> MatchTypes(IReadOnlyList<ResourceReferenceTypeRow> types, string term)
  {
    string text = term.Trim().TrimEnd(':');
    if (text.Length == 0)
    {
      return types;
    }

    List<ResourceReferenceTypeRow> matches = [];
    foreach (ResourceReferenceTypeRow resourceReferenceTypeRow in types)
    {
      if (resourceReferenceTypeRow.Prefix.Contains(text, StringComparison.OrdinalIgnoreCase)
        || resourceReferenceTypeRow.DisplayName.Contains(text, StringComparison.OrdinalIgnoreCase))
      {
        matches.Add(resourceReferenceTypeRow);
      }
    }

    return matches;
  }

  private void ResetPicker()
  {
    SelectedResourceReferenceTypeRow = null;
    Term = "";
    Items = [];
    HasMore = false;
    IsSearching = false;
    Problem = null;
    HighlightedIndex = -1;
  }

  private void ShowTypes(string term)
  {
    SelectedResourceReferenceTypeRow = null;
    Term = term;
    Items = [];
    HasMore = false;
    IsSearching = false;
    Problem = null;
    HighlightedIndex = VisibleTypes.Count > 0 ? 0 : -1;
  }

  private int BeginSearch(string term)
  {
    Term = term;
    IsSearching = true;
    Problem = null;
    return ++SearchGeneration;
  }

  private void ApplySearch(ResourceReferenceSearch resourceReferenceSearch)
  {
    Items = resourceReferenceSearch.Items;
    HasMore = resourceReferenceSearch.HasMore;
    Problem = resourceReferenceSearch.Problem;
    IsSearching = false;
    HighlightedIndex = Items.Count > 0 ? 0 : -1;
  }

  private static async Task SearchAsync
  (
    Func<AskReferenceState> state,
    IApiService apiService,
    int generation,
    TimeSpan delay,
    CancellationToken cancellationToken
  )
  {
    if (delay > TimeSpan.Zero)
    {
      await Task.Delay(delay, cancellationToken);
      if (state().SearchGeneration != generation)
      {
        return;
      }
    }

    AskReferenceState currentAskReferenceState = state();
    ResourceReferenceType? resourceReferenceType = ResourceReferenceRegistry.Find(currentAskReferenceState.SelectedResourceReferenceTypeRow?.Prefix);
    if (resourceReferenceType is null)
    {
      return;
    }

    ResourceReferenceSearch resourceReferenceSearch = await resourceReferenceType.SearchAsync(apiService, currentAskReferenceState.Term, cancellationToken);
    AskReferenceState afterAskReferenceState = state();
    if (afterAskReferenceState.SearchGeneration == generation && afterAskReferenceState.SelectedResourceReferenceTypeRow?.Prefix == resourceReferenceType.Prefix)
    {
      afterAskReferenceState.ApplySearch(resourceReferenceSearch);
    }
  }
}
