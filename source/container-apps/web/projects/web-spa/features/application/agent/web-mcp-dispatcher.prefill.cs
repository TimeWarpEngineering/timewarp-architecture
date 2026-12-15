#region Purpose
// Validates a WebMCP prefill call, waits for approval, and stores the draft.
#endregion

#region Design
// Validation runs before the prompt, so a draft that cannot apply never asks. The prompt shows
// the pretty-printed suggestion. Prefill tools are page-bound by construction: SelectAsync
// skips an action that is not page-bound, so approval always waits on this path and a path
// change cancels the call. The suggestion action is what executes. The submit action is not
// saved.
// name is the canonical Prefill.<Action> name InvokeTool resolved from the wire alias, so the
// banner, the recheck and the results use the dotted name (task 614).
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class WebMcpDispatcher
{
  private async Task<string> PrefillAsync(string path, string name, CatalogAgentTool catalogAgentTool, string? argumentsJson)
  {
    if (catalogAgentTool.ActionCatalogEntry is null)
    {
      return Error(name, UnavailableError);
    }

    Type? detailsType = FormPrefill.DetailsType(catalogAgentTool.ActionCatalogEntry.ActionType);
    if (detailsType is null)
    {
      return Error(name, UnavailableError);
    }

    if (!FormPrefill.TryNormalize(
      detailsType,
      argumentsJson,
      out string suggestionJson,
      out string? error,
      out IReadOnlyList<string> fields))
    {
      return Serialize(new FormPrefill.Result(Drafted: false, error, fields));
    }

    if (catalogAgentTool.RequiresApproval)
    {
      if (!WebMcpApprovalGate.TryBegin(out WebMcpCallId webMcpCallId, out Task<bool> decision))
      {
        return Error(name, BusyError);
      }

      (bool approved, bool navigated) = await WaitForApprovalAsync
      (
        webMcpCallId,
        decision,
        name,
        FormPrefill.Render(suggestionJson),
        pageBound: true
      );
      if (navigated || !IsOnPath(path))
      {
        return Error(name, PageChangedError);
      }

      if (!approved)
      {
        return Serialize(new WebMcpRejected(name, Approved: false));
      }

      CatalogAgentTool? currentCatalogAgentTool = await FindOfferedAsync(path, name);
      if (currentCatalogAgentTool?.ActionCatalogEntry is null || currentCatalogAgentTool.OffPageRoute is not null || !currentCatalogAgentTool.Prefill)
      {
        return Error(name, UnavailableError);
      }

      if (!IsOnPath(path))
      {
        return Error(name, PageChangedError);
      }

      catalogAgentTool = currentCatalogAgentTool;
    }

    if (catalogAgentTool.ActionCatalogEntry is null)
    {
      return Error(name, UnavailableError);
    }

    string? denial = await CredentialDenialAsync(catalogAgentTool.ActionCatalogEntry.Permissions);
    if (denial is not null)
    {
      return Error(name, denial);
    }

    FormPrefill.Result draftedResult = await FormPrefill.DispatchAsync
    (
      CatalogActionCatalog,
      Store,
      catalogAgentTool.ActionCatalogEntry,
      suggestionJson,
      fields,
      CancellationToken.None
    );
    return Serialize(draftedResult);
  }
}
