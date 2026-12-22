#region Purpose
// The JSON an Ask message carries for its tagged elements, and the text block it is sent in.
#endregion

#region Design
// Task 346. One object per tag: kind, label, text, dataQa, landmark, route, and, when the element
// stands for a referenceable resource, reference (token, type, idType, id), the same shape as a
// page_context.references entry. Nothing else about the element is sent: no markup, attributes,
// styles, or values of form inputs. AskTagChatClient appends Message to the user message it
// sends; page_context.tags lists the tags already sent in the conversation with the same Json.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public static class AskTagPayload
{
  public const string MessageHeading =
    "Elements I tagged on the page (see page_context.tags for the ones sent earlier):\n";

  public static JsonArray Json(IReadOnlyList<AskTag> tags)
  {
    ArgumentNullException.ThrowIfNull(tags);
    JsonArray jsonArray = [];
    foreach (AskTag askTag in tags)
    {
      JsonObject entryJsonObject = new()
      {
        ["kind"] = askTag.Kind,
        ["label"] = askTag.Label,
        ["text"] = askTag.Text,
        ["dataQa"] = askTag.DataQa,
        ["landmark"] = askTag.Landmark,
        ["route"] = askTag.Route,
      };
      if (askTag.ResourceReferenceItem is { } resourceReferenceItem)
      {
        entryJsonObject["reference"] = new JsonObject
        {
          ["token"] = resourceReferenceItem.Token,
          ["type"] = resourceReferenceItem.Prefix,
          ["idType"] = resourceReferenceItem.IdTypeName,
          ["id"] = resourceReferenceItem.Id,
        };
      }

      jsonArray.Add((JsonNode)entryJsonObject);
    }

    return jsonArray;
  }

  public static string Message(IReadOnlyList<AskTag> tags) => MessageHeading + Json(tags).ToJsonString();
}
