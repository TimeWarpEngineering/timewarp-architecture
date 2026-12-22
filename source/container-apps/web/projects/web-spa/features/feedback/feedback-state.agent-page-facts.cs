#region Purpose
// page_context facts for the pages that declare feedback actions (the list and one filing).
#endregion

#region Design
// The filings list (first 20: id, title, kind) lets the agent open or reference an item by id.
// Draft facts are presence only; the draft text stays on the form. On one filing's page the path
// ends with its id: openFeedbackId names it, purpose says so, and openItem is added once the
// loaded Current is that item, so a stale Current from another filing never shows.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

partial class FeedbackState : IAgentPageFacts
{
  private const int AgentFilingCap = 20;

  public void AddAgentPageFacts(JsonObject documentJsonObject, string path)
  {
    ArgumentNullException.ThrowIfNull(documentJsonObject);
    ArgumentNullException.ThrowIfNull(path);
    documentJsonObject["page"] = "Feedback";
    JsonArray filingsJsonArray = [];
    foreach (ListMyFeedback.Item item in Items.Take(AgentFilingCap))
    {
      filingsJsonArray.Add
      (
        (JsonNode?)new JsonObject
        {
          ["id"] = item.FeedbackItemId.ToString(),
          ["title"] = item.Title,
          ["kind"] = item.FeedbackKind.ToString(),
        }
      );
    }

    documentJsonObject["filingsLoaded"] = FilingsLoaded;
    documentJsonObject["filingCount"] = Items.Count;
    documentJsonObject["filings"] = filingsJsonArray;
    documentJsonObject["emailCopyAvailable"] = EmailCopyAvailable;
    documentJsonObject["draftAttachmentCount"] = DraftAttachments.Count;
    if (ComposerActive)
    {
      documentJsonObject["draft"] = new JsonObject
      {
        ["kind"] = DraftKind,
        ["hasTitle"] = DraftHasTitle,
        ["hasBody"] = DraftHasBody,
      };
    }

    string last = path[(path.LastIndexOf('/', StringComparison.Ordinal) + 1)..];
    if (!FeedbackItemId.TryParse(last, CultureInfo.InvariantCulture, out FeedbackItemId openFeedbackItemId))
    {
      return;
    }

    documentJsonObject["purpose"] = "One feedback item you filed.";
    documentJsonObject["openFeedbackId"] = openFeedbackItemId.ToString();
    if (CurrentResponse is not null && CurrentResponse.FeedbackItemId == openFeedbackItemId)
    {
      documentJsonObject["openItem"] = new JsonObject
      {
        ["id"] = CurrentResponse.FeedbackItemId.ToString(),
        ["title"] = CurrentResponse.Title,
        ["kind"] = CurrentResponse.FeedbackKind.ToString(),
      };
    }
  }
}
