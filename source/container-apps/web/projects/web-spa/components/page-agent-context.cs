#region Purpose
// JSON facts about the current page that an agent reads before it calls a tool.
#endregion

#region Design
// Every route gets the same envelope: path, title, purpose, headings, summary, forms, buttons,
// items, tools, and screenshot. Title and purpose come from PageRegistry (the [Page] Description),
// not a second list. An unknown route uses the path as the title and a fixed fallback purpose.
// A registry URL other than / also matches as a prefix, longest first, so /Feedback/{id} takes
// the Feedback title. The open item then replaces purpose with the one-item sentence.
// Headings, summary, forms, buttons, and items are the bounded text walk PageSurfaceJsModule
// returns. Live callers (the WebMCP dispatcher and Ask's page_context function) walk the page when
// the tool is called and pass that JSON in. When there is no live walk (TrySummarizeAsync
// returned null), the copy SyncWebMcp stored on AgentSurfaceState is used only when its
// PageSurfacePath is this path, so one page's text never appears on another. Caps, applied
// again here: 40 headings of 200 characters, 2,000 summary characters, 30 buttons of 120, 10
// forms (name 120, 20 fields of 80), 40 items (id 80, text 200), and 500 elements in the walk.
// The document cap is 12,000 characters by default; Ask passes a smaller one for its
// instructions. Over the cap, surface text is dropped whole, in order summary, items, forms,
// buttons, headings, so the JSON stays valid. Page facts are bounded by their own caps and are
// not dropped. Text is always present; an empty walk yields empty arrays and an empty summary.
// screenshot (task 303-001) is null until someone explicitly captures this path (a click or an
// approved tool call; ScreenshotState.Latest). Then it is that capture's metadata only: width,
// height, contentType, byteLength, masked, capturedAt, selector, and sentToAsk (Ask sent it in
// this conversation). The picture itself never goes in this text document; it reaches a model as
// image content or a WebMCP result. Text stays first and complete either way.
// Page facts have no per-route cases (task 300): the states that own the actions the page
// declares ([Page(AgentActions = ...)], via PageAgentScope.StateTypesFor) add their own when they
// implement IAgentPageFacts (credentials, profile, site settings, feedback): ids, flags, the
// records a replace-whole command must echo, filings capped at 20. A page with no agent actions
// gets the envelope only. tools is the names the caller is offering, or, when omitted, navigate,
// site_map and page_context. Live callers pass the offered names.
// page_context is not a catalog action and does not require approval.
// references (task 345) lists the @ references the person chose in this conversation
// (AskReferenceState, current ConversationGeneration only): token, type prefix, idType, id, and
// label (capped at 120 characters). It is what resolves an @prefix:id token in a message to a
// typed id the agent can pass to a tool parameter of that type. It names, it does not grant:
// every tool call is re-authorized by the server. It is a page fact and is not dropped by the cap.
// tags (task 346) lists the elements the person tagged with Ask's Tag and already sent in this
// conversation (AskTagState.SentFor, current ConversationGeneration only), in the AskTagPayload
// shape: kind, label, text, dataQa, landmark, route, and the 345 reference when the element is a
// referenceable resource. Chips not yet sent are not listed; they travel with their message.
// tags is a page fact too and is not dropped by the cap.
// assistant (task 635) describes the in-app Ask panel for an agent: name, enabled (whether the
// administrator has it on; false means the site shows no Ask button, panel or Ctrl-K row), and
// readiness (CatalogAgentReadiness: Unknown, Configured, NotConfigured, Unauthenticated, Error or
// Off). An agent reading page_context over WebMCP is not told to use an assistant that is off.
// It is a page fact and is not dropped by the cap.
#endregion

namespace TimeWarp.Architecture.Components;

public static class PageAgentContext
{
  public const string ToolName = "page_context";

  public const string ToolDescription =
    "Facts about the current page: title, purpose, visible text, item ids, flags, and tool names.";

  public const string EmptyInputSchema =
    """{"type":"object","properties":{},"additionalProperties":false}""";

  public const string SurfaceRootSelector = ".twe-page__body";

  public const string UnknownPurpose = "This route has no navigation-destination description.";

  public const int SummaryCap = 2_000;

  public const int DocumentCap = 12_000;

  private const int HeadingCap = 40;

  private const int ButtonCap = 30;

  private const int FormCap = 10;

  private const int ItemCap = 40;

  private const int HeadingTextCap = 200;

  private const int ButtonTextCap = 120;

  private const int FormNameCap = 120;

  private const int FieldCap = 20;

  private const int FieldTextCap = 80;

  private const int ItemIdCap = 80;

  private const int ItemTextCap = 200;

  private const int ReferenceLabelCap = 120;

  public static string Describe(IStore store, string? path) => Describe(store, path, toolNames: null);

  public static string Describe(IStore store, string? path, IReadOnlyList<string>? toolNames) =>
    Describe(store, path, toolNames, liveSurfaceJson: null, DocumentCap);

  public static string Describe
  (
    IStore store,
    string? path,
    IReadOnlyList<string>? toolNames,
    string? liveSurfaceJson,
    int maxLength
  )
  {
    ArgumentNullException.ThrowIfNull(store);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxLength);
    string normalized = PageAgentScope.Normalize(path);
    JsonObject documentJsonObject = Envelope(store, normalized, toolNames, liveSurfaceJson);
    foreach (Type stateType in PageAgentScope.StateTypesFor(normalized))
    {
      if (store.GetState(stateType) is IAgentPageFacts agentPageFacts)
      {
        agentPageFacts.AddAgentPageFacts(documentJsonObject, normalized);
      }
    }

    return Bound(documentJsonObject, maxLength);
  }

  private static JsonObject Envelope
  (
    IStore store,
    string path,
    IReadOnlyList<string>? toolNames,
    string? liveSurfaceJson
  )
  {
    (string title, string purpose) = Identity(path);
    JsonObject documentJsonObject = new()
    {
      ["path"] = path,
      ["title"] = title,
      ["purpose"] = purpose,
      ["headings"] = new JsonArray(),
      ["summary"] = "",
      ["forms"] = new JsonArray(),
      ["buttons"] = new JsonArray(),
      ["items"] = new JsonArray(),
      ["tools"] = ToolNames(toolNames),
      ["references"] = References(store),
      ["tags"] = AskTagPayload.Json(store.GetState<AskTagState>().SentFor(store.GetState<AgentSurfaceState>().ConversationGeneration)),
      ["assistant"] = Assistant(store.GetState<AgentSurfaceState>()),
      ["screenshot"] = Screenshot(store, path),
    };
    MergeSurface(documentJsonObject, SurfaceFor(store.GetState<AgentSurfaceState>(), path, liveSurfaceJson));
    return documentJsonObject;
  }

  private static JsonObject Assistant(AgentSurfaceState agentSurfaceState) =>
    new()
    {
      ["name"] = agentSurfaceState.AssistantName,
      ["enabled"] = agentSurfaceState.AssistantEnabled,
      ["readiness"] = agentSurfaceState.AssistantEnabled
        ? agentSurfaceState.ChatCatalogAgentReadiness.ToString()
        : nameof(CatalogAgentReadiness.Off),
    };

  private static JsonObject? Screenshot(IStore store, string path)
  {
    ScreenshotCapture? screenshotCapture = store.GetState<ScreenshotState>().LatestScreenshotCapture;
    if (screenshotCapture is null || !string.Equals(screenshotCapture.Path, path, StringComparison.OrdinalIgnoreCase))
    {
      return null;
    }

    int generation = store.GetState<AgentSurfaceState>().ConversationGeneration;
    return new JsonObject
    {
      ["width"] = screenshotCapture.Width,
      ["height"] = screenshotCapture.Height,
      ["contentType"] = ScreenshotState.ContentType,
      ["byteLength"] = screenshotCapture.Png.Length,
      ["masked"] = screenshotCapture.Masked,
      ["capturedAt"] = screenshotCapture.CapturedAt.ToString("O", CultureInfo.InvariantCulture),
      ["selector"] = screenshotCapture.Selector,
      ["sentToAsk"] = store.GetState<ScreenshotState>().AskSentFor(generation, screenshotCapture.Id),
    };
  }

  private static JsonArray References(IStore store)
  {
    int generation = store.GetState<AgentSurfaceState>().ConversationGeneration;
    JsonArray referencesJsonArray = [];
    foreach (ResourceReferenceItem resourceReferenceItem in store.GetState<AskReferenceState>().ChosenFor(generation))
    {
      referencesJsonArray.Add((JsonNode?)new JsonObject
      {
        ["token"] = resourceReferenceItem.Token,
        ["type"] = resourceReferenceItem.Prefix,
        ["idType"] = resourceReferenceItem.IdTypeName,
        ["id"] = resourceReferenceItem.Id,
        ["label"] = resourceReferenceItem.Label.Length <= ReferenceLabelCap ? resourceReferenceItem.Label : resourceReferenceItem.Label[..ReferenceLabelCap],
      });
    }

    return referencesJsonArray;
  }

  private static (string Title, string Purpose) Identity(string path)
  {
    foreach (PageRegistryEntry pageRegistryEntry in PageRegistry.All)
    {
      if (string.Equals(pageRegistryEntry.Url, path, StringComparison.OrdinalIgnoreCase))
      {
        return (pageRegistryEntry.Title, PurposeOf(pageRegistryEntry));
      }
    }

    PageRegistryEntry? prefixPageRegistryEntry = null;
    foreach (PageRegistryEntry entryPageRegistryEntry in PageRegistry.All)
    {
      if (entryPageRegistryEntry.Url.Length <= 1)
      {
        continue;
      }

      if (!path.StartsWith(entryPageRegistryEntry.Url + "/", StringComparison.OrdinalIgnoreCase))
      {
        continue;
      }

      if (prefixPageRegistryEntry is null || entryPageRegistryEntry.Url.Length > prefixPageRegistryEntry.Url.Length)
      {
        prefixPageRegistryEntry = entryPageRegistryEntry;
      }
    }

    return prefixPageRegistryEntry is null ? (path, UnknownPurpose) : (prefixPageRegistryEntry.Title, PurposeOf(prefixPageRegistryEntry));
  }

  private static string PurposeOf(PageRegistryEntry pageRegistryEntry) =>
    string.IsNullOrWhiteSpace(pageRegistryEntry.Description) ? UnknownPurpose : pageRegistryEntry.Description;

  private static JsonArray ToolNames(IReadOnlyList<string>? toolNames)
  {
    JsonArray namesJsonArray = [];
    if (toolNames is not null)
    {
      foreach (string name in toolNames)
      {
        namesJsonArray.Add((JsonNode?)name);
      }

      return namesJsonArray;
    }

    namesJsonArray.Add((JsonNode?)AgentNavigate.ToolName);
    namesJsonArray.Add((JsonNode?)AgentSiteMap.ToolName);
    namesJsonArray.Add((JsonNode?)ToolName);
    return namesJsonArray;
  }

  private static string? SurfaceFor(AgentSurfaceState agentSurfaceState, string path, string? liveSurfaceJson)
  {
    if (!string.IsNullOrWhiteSpace(liveSurfaceJson))
    {
      return liveSurfaceJson;
    }

    return string.Equals(agentSurfaceState.PageSurfacePath, path, StringComparison.OrdinalIgnoreCase)
      ? agentSurfaceState.PageSurfaceJson
      : null;
  }

  private static void MergeSurface(JsonObject documentJsonObject, string? surfaceJson)
  {
    if (string.IsNullOrWhiteSpace(surfaceJson))
    {
      return;
    }

    JsonNode? parsedJsonNode;
    try
    {
      parsedJsonNode = JsonNode.Parse(surfaceJson);
    }
    catch (JsonException)
    {
      return;
    }

    if (parsedJsonNode is not JsonObject surfaceJsonObject)
    {
      return;
    }

    documentJsonObject["headings"] = Texts(surfaceJsonObject["headings"], HeadingCap, HeadingTextCap);
    documentJsonObject["buttons"] = Texts(surfaceJsonObject["buttons"], ButtonCap, ButtonTextCap);
    documentJsonObject["forms"] = Forms(surfaceJsonObject["forms"]);
    documentJsonObject["items"] = Items(surfaceJsonObject["items"]);
    documentJsonObject["summary"] = Clip(Text(surfaceJsonObject["summary"]), SummaryCap);
  }

  private static JsonArray Texts(JsonNode? sourceJsonNode, int cap, int textCap)
  {
    JsonArray copyJsonArray = [];
    if (sourceJsonNode is not JsonArray valuesJsonArray)
    {
      return copyJsonArray;
    }

    foreach (JsonNode? valueJsonNode in valuesJsonArray)
    {
      if (copyJsonArray.Count == cap)
      {
        break;
      }

      string text = Clip(Text(valueJsonNode), textCap);
      if (text.Length > 0)
      {
        copyJsonArray.Add((JsonNode?)text);
      }
    }

    return copyJsonArray;
  }

  private static JsonArray Forms(JsonNode? sourceJsonNode)
  {
    JsonArray copyJsonArray = [];
    if (sourceJsonNode is not JsonArray formsJsonArray)
    {
      return copyJsonArray;
    }

    foreach (JsonNode? formJsonNode in formsJsonArray)
    {
      if (copyJsonArray.Count == FormCap)
      {
        break;
      }

      if (formJsonNode is JsonObject valueJsonObject)
      {
        copyJsonArray.Add
        (
          (JsonNode?)new JsonObject
          {
            ["name"] = Clip(Text(valueJsonObject["name"]), FormNameCap),
            ["fields"] = Texts(valueJsonObject["fields"], FieldCap, FieldTextCap),
          }
        );
      }
    }

    return copyJsonArray;
  }

  private static JsonArray Items(JsonNode? sourceJsonNode)
  {
    JsonArray copyJsonArray = [];
    if (sourceJsonNode is not JsonArray itemsJsonArray)
    {
      return copyJsonArray;
    }

    foreach (JsonNode? itemJsonNode in itemsJsonArray)
    {
      if (copyJsonArray.Count == ItemCap)
      {
        break;
      }

      if (itemJsonNode is JsonObject valueJsonObject)
      {
        copyJsonArray.Add
        (
          (JsonNode?)new JsonObject
          {
            ["id"] = Clip(Text(valueJsonObject["id"]), ItemIdCap),
            ["text"] = Clip(Text(valueJsonObject["text"]), ItemTextCap),
          }
        );
      }
    }

    return copyJsonArray;
  }

  private static string Text(JsonNode? jsonNode) =>
    jsonNode is JsonValue jsonValue && jsonValue.TryGetValue(out string? text) && text is not null ? text : "";

  private static string Clip(string text, int cap) => text.Length <= cap ? text : text[..cap];

  private static string Bound(JsonObject documentJsonObject, int maxLength)
  {
    string json = documentJsonObject.ToJsonString();
    foreach (string name in (string[])["summary", "items", "forms", "buttons", "headings"])
    {
      if (json.Length <= maxLength)
      {
        return json;
      }

      documentJsonObject[name] = name == "summary" ? "" : new JsonArray();
      json = documentJsonObject.ToJsonString();
    }

    return json;
  }
}
