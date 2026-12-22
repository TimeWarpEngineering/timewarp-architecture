#region Purpose
// Builds Prefill tools for edit-form submit actions and dispatches the draft storage action.
#endregion

#region Design
// The tool is synthetic, like navigate: it is not itself a catalog entry. The suggestion action
// (FormSuggestionState.SetFormSuggestion) is a catalog entry so Dispatch can Execute it.
// ISender.Send is TWA0022 in this project, so the pipeline does not call Send.
// Opt-in is derived, not declared (task 508). A catalog action is an edit-form submit when a
// page lists it in [Page(AgentActions = ...)] and its public Command property's type implements
// exactly one I*Details interface (tw-web-api-contracts: the edit form binds that interface).
// The [EditFormSubmit] attribute that 490 used is deleted: it repeated what the contract and the
// page already say. The draft schema and the accepted keys are that interface's properties, so
// RoleId and Version are never drafted. A page renders FormPrefillScope<TSubmit> around
// the form to apply the draft; FormPrefillConvention_Should_ fails when a derived submit has no
// scope in this assembly. Product slices are not named here. Normalization and apply live on the
// other part of this type. Approval is Ask before editing on the page, and never for the
// off-page navigate offer. The form copies fields locally and then clears the suggestion.
// The description names the draft tool by its wire name and the submit only as the form's
// submit, so the model calls the draft tool and knows drafting does not save (task 614).
// ArgumentsMustBeObjectError: The error when prefill arguments are not a JSON object.
// Result: Draft result. Drafted is false when the arguments are not a draft.
// SuggestionTypes: The draft storage action type when the catalog has it. It is never an agent tool.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public static partial class FormPrefill
{
  public const string Prefix = "Prefill.";

  public const string ArgumentsMustBeObjectError = "Prefill arguments must be a JSON object.";

  public const string NoFieldMatchedPrefix = "No field matched.";

  public sealed record Result(
    [property: JsonPropertyName("drafted")] bool Drafted,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [property: JsonPropertyName("error")] string? Error,
    [property: JsonPropertyName("fields")] IReadOnlyList<string> Fields);

  public static string ToolName(string actionName)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(actionName);
    return Prefix + actionName;
  }

  public static HashSet<Type> SuggestionTypes(IEnumerable<ActionCatalogEntry> entries)
  {
    ArgumentNullException.ThrowIfNull(entries);
    HashSet<Type> types = [];
    foreach (ActionCatalogEntry actionCatalogEntry in entries)
    {
      if (actionCatalogEntry.ActionType == typeof(FormSuggestionState.SetFormSuggestionActionSet.Action))
      {
        types.Add(actionCatalogEntry.ActionType);
      }
    }

    return types;
  }

  public static Type? DetailsType(Type actionType)
  {
    ArgumentNullException.ThrowIfNull(actionType);
    PropertyInfo? commandPropertyInfo = actionType.GetProperty("Command", BindingFlags.Instance | BindingFlags.Public);
    if (commandPropertyInfo?.GetMethod is null)
    {
      return null;
    }

    Type? foundType = null;
    foreach (Type candidateType in commandPropertyInfo.PropertyType.GetInterfaces())
    {
      if (!candidateType.Name.StartsWith('I', StringComparison.Ordinal) || !candidateType.Name.EndsWith("Details", StringComparison.Ordinal))
      {
        continue;
      }

      if (foundType is not null)
      {
        return null;
      }

      foundType = candidateType;
    }

    return foundType;
  }

  public static bool IsEditFormSubmit(Type actionType)
  {
    ArgumentNullException.ThrowIfNull(actionType);
    return DetailsType(actionType) is not null && PageAgentScope.IsPageBound(actionType);
  }

  public static async Task<IReadOnlyList<CatalogAgentTool>> SelectAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService,
    IEnumerable<ActionCatalogEntry> entries,
    string? path,
    AgentEditMode agentEditMode,
    CancellationToken cancellationToken
  )
  {
    ArgumentNullException.ThrowIfNull(userClaimsPrincipal);
    ArgumentNullException.ThrowIfNull(authorizationService);
    ArgumentNullException.ThrowIfNull(entries);
    cancellationToken.ThrowIfCancellationRequested();

    if (userClaimsPrincipal.Identity?.IsAuthenticated != true)
    {
      return [];
    }

    List<ActionCatalogEntry> entryList = [.. entries];
    if (SuggestionTypes(entryList).Count == 0)
    {
      return [];
    }

    List<CatalogAgentTool> tools = [];
    foreach (ActionCatalogEntry actionCatalogEntry in entryList)
    {
      if (!actionCatalogEntry.Visibility.HasFlag(ActionVisibility.Agent) || !IsEditFormSubmit(actionCatalogEntry.ActionType))
      {
        continue;
      }

      Type detailsType = DetailsType(actionCatalogEntry.ActionType)!;

      if (!await CommandPaletteRoster.IsPermittedAsync(userClaimsPrincipal, authorizationService, actionCatalogEntry))
      {
        continue;
      }

      bool onPage = PageAgentScope.Serves(path, actionCatalogEntry.ActionType);
      string? offPage = null;
      if (!onPage)
      {
        offPage = PageAgentScope.PrimaryPage(actionCatalogEntry.ActionType);
        if (offPage is null)
        {
          continue;
        }
      }

      string description =
        "Call " + CatalogToolName.ToWire(ToolName(actionCatalogEntry.Name))
        + " to draft values onto the form that " + CatalogToolName.ToWire(actionCatalogEntry.Name)
        + " submits. Drafting does not save or submit. Every field is optional; only fields you pass are written onto the form for the person to review.";
      if (offPage is not null)
      {
        description += " It runs only on " + offPage
          + ". From any other page it does not run and returns a navigate offer.";
      }
      else if (agentEditMode == AgentEditMode.AskBeforeEditing)
      {
        description += " The person approves the draft first.";
      }
      else
      {
        description += " It runs without a prompt in this conversation.";
      }

      tools.Add(new CatalogAgentTool
      (
        ToolName(actionCatalogEntry.Name),
        description,
        CatalogAgentSchema.OptionalCommand(detailsType),
        RequiresApproval: onPage && agentEditMode == AgentEditMode.AskBeforeEditing,
        actionCatalogEntry,
        offPage,
        Prefill: true
      ));
    }

    tools.Sort(static (leftCatalogAgentTool, rightCatalogAgentTool) => string.CompareOrdinal(leftCatalogAgentTool.Name, rightCatalogAgentTool.Name));
    return tools;
  }

  public static async Task<Result> DispatchAsync
  (
    IActionCatalog actionCatalog,
    IStore store,
    ActionCatalogEntry submitActionCatalogEntry,
    string suggestionJson,
    IReadOnlyList<string> fields,
    CancellationToken cancellationToken
  )
  {
    ArgumentNullException.ThrowIfNull(actionCatalog);
    ArgumentNullException.ThrowIfNull(store);
    ArgumentNullException.ThrowIfNull(submitActionCatalogEntry);
    ArgumentNullException.ThrowIfNull(suggestionJson);
    ArgumentNullException.ThrowIfNull(fields);
    cancellationToken.ThrowIfCancellationRequested();

    if (!IsEditFormSubmit(submitActionCatalogEntry.ActionType))
    {
      throw new InvalidOperationException($"'{submitActionCatalogEntry.Name}' is not an edit-form submit.");
    }

    ActionCatalogEntry? suggestionActionCatalogEntry = null;
    foreach (ActionCatalogEntry actionCatalogEntry in actionCatalog.Entries)
    {
      if (actionCatalogEntry.ActionType == typeof(FormSuggestionState.SetFormSuggestionActionSet.Action))
      {
        suggestionActionCatalogEntry = actionCatalogEntry;
        break;
      }
    }

    if (suggestionActionCatalogEntry is null)
    {
      throw new InvalidOperationException("No catalog entry executes FormSuggestionState.SetFormSuggestion.");
    }

    await suggestionActionCatalogEntry.Execute(store, [FormSuggestionState.KeyFor(submitActionCatalogEntry.ActionType), suggestionJson], cancellationToken);
    return new Result(Drafted: true, Error: null, fields);
  }

}
