#region Purpose
// Ask Tag: pick mode, composer chips, the semantic payload a message carries, the
// resource mapping of a picked row, and the privacy rules on what can be attached.
#endregion

#region Design
// C-create in-proc SPA ServiceProvider per test (no Aspire), like the @ reference tests: a
// controllable principal decides which resource references survive. The browser is a FakeItEasy
// IJSRuntime whose ask-tag.js module arms on Start (or when the test says) and answers
// from the test (a candidate's JSON, "" for a cancel, or a pending task the test completes after
// CancelPick). Choose is driven directly for
// the chip and payload rules. The chat client is exercised over a recording inner client, so the
// payload test sees exactly what would reach the model. Privacy has two halves: the state refuses
// a reference the user may not list, and AuthorizeView content the user cannot see is never
// rendered, so the mark ask-tag.ts looks for is absent (Section rendered with HtmlRenderer).
// The pointer and keyboard overlay is the Playwright Ask sign-in test.
// Cancel_A_Pick_That_Is_Still_Arming: Cancel (or a location change) while Start is on its way names that pick, so the browser refuses or ends it, and the panel never says "picking" for it.
// Send_A_Semantic_Payload_With_The_Message_And_Keep_It_In_Page_Context: Instructions are re-rendered per request on a clone, so the caller's options are untouched.
#endregion

namespace AskTag_;

[TestTag("Unit")]
internal partial class AskTag_Should_
{
  private const string FeedbackId = "11111111-1111-1111-1111-111111111111";

  private const string Route = "/Admin/Feedback";

  private static readonly string[] Administrator = [.. PermissionIds.All];

  private static readonly string[] Member =
  [
    PermissionIds.ProfileRead,
    PermissionIds.SettingsRead,
    PermissionIds.FeedbackFileSelf,
    PermissionIds.CredentialManageSelf,
  ];

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AskTag_Should_>();

  public static async Task Enter_Pick_Mode_And_Attach_The_Chosen_Element()
  {
    TaskCompletionSource<string?> answerTaskCompletionSource = new();
    using TagSpa tagSpa = new(Administrator, () => new ValueTask<string?>(answerTaskCompletionSource.Task));
    using SpaTestScope spaTestScope = SpaTestScope.Create(tagSpa);

    Task pick = spaTestScope.Send(new AskTagState.StartPickActionSet.Action(Route)).AsTask();
    AskTagState askTagState = spaTestScope.Store.GetState<AskTagState>();
    askTagState.IsPicking.ShouldBeTrue();
    pick.IsCompleted.ShouldBeFalse();

    answerTaskCompletionSource.SetResult(RowJson(ListFeedback.ReferencePrefix));
    await pick;

    askTagState = spaTestScope.Store.GetState<AskTagState>();
    askTagState.IsPicking.ShouldBeFalse();
    AskTag askTag = askTagState.AttachedFor(0).ShouldHaveSingleItem();
    askTag.ChipText.ShouldBe("Feedback row: Dark theme broken");
    askTag.Route.ShouldBe(Route);
    askTag.DataQa.ShouldBe("AdminFeedbackRow");
    askTag.Landmark.ShouldBe("Card: Feedback");
  }

  public static async Task Attach_Nothing_When_Pick_Mode_Is_Cancelled()
  {
    using (TagSpa tagSpa = new(Administrator, () => new ValueTask<string?>("")))
    using (SpaTestScope spaTestScope = SpaTestScope.Create(tagSpa))
    {
      await spaTestScope.Send(new AskTagState.StartPickActionSet.Action(Route));
      AskTagState askTagState = spaTestScope.Store.GetState<AskTagState>();
      askTagState.IsPicking.ShouldBeFalse();
      askTagState.Attached.ShouldBeEmpty();
    }

    TaskCompletionSource<string?> lateTaskCompletionSource = new();
    using (TagSpa spaTagSpa = new(Administrator, () => new ValueTask<string?>(lateTaskCompletionSource.Task)))
    using (SpaTestScope scopeSpaTestScope = SpaTestScope.Create(spaTagSpa))
    {
      Task pick = scopeSpaTestScope.Send(new AskTagState.StartPickActionSet.Action(Route)).AsTask();
      await scopeSpaTestScope.Send(new AskTagState.CancelPickActionSet.Action());
      scopeSpaTestScope.Store.GetState<AskTagState>().IsPicking.ShouldBeFalse();
      lateTaskCompletionSource.SetResult(RowJson(ListFeedback.ReferencePrefix));
      await pick;
      AskTagState stateAskTagState = scopeSpaTestScope.Store.GetState<AskTagState>();
      stateAskTagState.IsPicking.ShouldBeFalse();
      stateAskTagState.Attached.ShouldBeEmpty();
    }
  }

  public static async Task Say_Picking_Only_Once_The_Browser_Has_Armed_The_Pick()
  {
    TaskCompletionSource<bool> startTaskCompletionSource = new();
    TaskCompletionSource<string?> answerTaskCompletionSource = new();
    using TagSpa tagSpa = new(Administrator, () => new ValueTask<string?>(answerTaskCompletionSource.Task), () => new ValueTask<bool>(startTaskCompletionSource.Task));
    using SpaTestScope spaTestScope = SpaTestScope.Create(tagSpa);

    Task pick = spaTestScope.Send(new AskTagState.StartPickActionSet.Action(Route)).AsTask();
    AskTagState askTagState = spaTestScope.Store.GetState<AskTagState>();
    askTagState.IsPicking.ShouldBeFalse();
    askTagState.IsPickPending.ShouldBeTrue();

    startTaskCompletionSource.SetResult(true);
    spaTestScope.Store.GetState<AskTagState>().IsPicking.ShouldBeTrue();
    answerTaskCompletionSource.SetResult(RowJson(ListFeedback.ReferencePrefix));
    await pick;
    askTagState = spaTestScope.Store.GetState<AskTagState>();
    askTagState.IsPicking.ShouldBeFalse();
    askTagState.IsPickPending.ShouldBeFalse();
    askTagState.AttachedFor(0).ShouldHaveSingleItem();
  }

  public static async Task Cancel_A_Pick_That_Is_Still_Arming()
  {
    TaskCompletionSource<bool> startTaskCompletionSource = new();
    using TagSpa tagSpa = new(Administrator, () => new ValueTask<string?>(RowJson(ListFeedback.ReferencePrefix)), () => new ValueTask<bool>(startTaskCompletionSource.Task));
    using SpaTestScope spaTestScope = SpaTestScope.Create(tagSpa);

    Task pick = spaTestScope.Send(new AskTagState.StartPickActionSet.Action(Route)).AsTask();
    string? token = spaTestScope.Store.GetState<AskTagState>().PickToken;
    token.ShouldNotBeNull();
    await spaTestScope.Send(new AskTagState.CancelPickActionSet.Action());
    tagSpa.ModuleCalls("CancelPick").ShouldBe([token]);

    startTaskCompletionSource.SetResult(true);
    await pick;
    AskTagState askTagState = spaTestScope.Store.GetState<AskTagState>();
    askTagState.IsPicking.ShouldBeFalse();
    askTagState.IsPickPending.ShouldBeFalse();
    askTagState.Attached.ShouldBeEmpty();
    tagSpa.ModuleCalls("CancelPick").ShouldBe([token, token]);
    tagSpa.ModuleCalls("Answer").ShouldBeEmpty();
  }

  public static async Task Add_And_Remove_Chips_Per_Conversation()
  {
    using TagSpa tagSpa = new(Administrator);
    using SpaTestScope spaTestScope = SpaTestScope.Create(tagSpa);

    await spaTestScope.Send(new AskTagState.ChooseActionSet.Action(Candidate("Card", "Your filings"), "/Feedback"));
    await spaTestScope.Send(new AskTagState.ChooseActionSet.Action(Candidate("Error bar", "OriginMismatch"), "/Feedback"));
    await spaTestScope.Send(new AskTagState.ChooseActionSet.Action(Candidate("Card", "Your filings"), "/Feedback"));
    AskTagState askTagState = spaTestScope.Store.GetState<AskTagState>();
    askTagState.Attached.Select(static askTag => askTag.ChipText).ShouldBe(["Error bar: OriginMismatch", "Card: Your filings"]);

    await spaTestScope.Send(new AskTagState.RemoveActionSet.Action(askTagState.Attached[0].Id));
    askTagState = spaTestScope.Store.GetState<AskTagState>();
    askTagState.Attached.ShouldHaveSingleItem().ChipText.ShouldBe("Card: Your filings");

    for (int index = 0; index < AskTagState.AttachedCap + 2; index++)
    {
      await spaTestScope.Send(new AskTagState.ChooseActionSet.Action(Candidate("Card", "Card " + index), "/"));
    }

    askTagState = spaTestScope.Store.GetState<AskTagState>();
    askTagState.Attached.Count.ShouldBe(AskTagState.AttachedCap);
    askTagState.Attached[^1].Label.ShouldBe("Card " + (AskTagState.AttachedCap + 1));

    await spaTestScope.Send(new AgentSurfaceState.NewConversationActionSet.Action());
    int generation = spaTestScope.Store.GetState<AgentSurfaceState>().ConversationGeneration;
    spaTestScope.Store.GetState<AskTagState>().AttachedFor(generation).ShouldBeEmpty();
  }

  public static async Task Send_A_Semantic_Payload_With_The_Message_And_Keep_It_In_Page_Context()
  {
    using TagSpa tagSpa = new(Administrator);
    using SpaTestScope spaTestScope = SpaTestScope.Create(tagSpa);

    AskTagCandidate noisyAskTagCandidate = new
    (
      Kind: "  Feedback   row ",
      Label: "Dark theme broken",
      Text: "Dark theme broken\n\n   Bug   Open " + new string('x', 1_000),
      DataQa: "AdminFeedbackRow",
      Landmark: "Card: Feedback",
      Reference: "@" + ListFeedback.ReferencePrefix + ":" + FeedbackId
    );
    await spaTestScope.Send(new AskTagState.ChooseActionSet.Action(noisyAskTagCandidate, Route));
    IReadOnlyList<AskTag> attached = spaTestScope.Store.GetState<AskTagState>().Attached;
    AskTag askTag = attached.ShouldHaveSingleItem();
    askTag.Kind.ShouldBe("Feedback row");
    askTag.Text.ShouldStartWith("Dark theme broken Bug Open x");
    askTag.Text.Length.ShouldBe(AskTagState.TextCap);

    RecordingChatClient innerRecordingChatClient = new();
    int marked = 0;
    using AskTagChatClient askTagChatClient = new
    (
      innerRecordingChatClient,
      () => spaTestScope.Store.GetState<AskTagState>().AttachedFor(spaTestScope.Store.GetState<AgentSurfaceState>().ConversationGeneration),
      async ids =>
      {
        marked++;
        await spaTestScope.Send(new AskTagState.MarkSentActionSet.Action(ids));
      },
      () => "instructions " + spaTestScope.Store.GetState<AskTagState>().Sent.Count
    );
    ChatMessage typedChatMessage = new(ChatRole.User, "What is wrong with this?");
    ChatOptions requestedChatOptions = new() { Instructions = "stale" };
    await foreach (ChatResponseUpdate _ in askTagChatClient.GetStreamingResponseAsync([typedChatMessage], requestedChatOptions))
    {
    }

    requestedChatOptions.Instructions.ShouldBe("stale");
    innerRecordingChatClient.Options.ShouldHaveSingleItem()!.Instructions.ShouldBe("instructions 0");

    marked.ShouldBe(1);
    typedChatMessage.Contents.Count.ShouldBe(1);
    ChatMessage sentChatMessage = innerRecordingChatClient.Requests.ShouldHaveSingleItem()[^1];
    sentChatMessage.Text.ShouldStartWith("What is wrong with this?");
    string payloadText = sentChatMessage.Contents.OfType<TextContent>().Last().Text;
    payloadText.ShouldStartWith(AskTagPayload.MessageHeading);
    using (JsonDocument payloadJsonDocument = JsonDocument.Parse(payloadText[AskTagPayload.MessageHeading.Length..]))
    {
      JsonElement entry = payloadJsonDocument.RootElement.EnumerateArray().ShouldHaveSingleItem();
      entry.GetProperty("kind").GetString().ShouldBe("Feedback row");
      entry.GetProperty("label").GetString().ShouldBe("Dark theme broken");
      entry.GetProperty("dataQa").GetString().ShouldBe("AdminFeedbackRow");
      entry.GetProperty("landmark").GetString().ShouldBe("Card: Feedback");
      entry.GetProperty("route").GetString().ShouldBe(Route);
      entry.GetProperty("reference").GetProperty("token").GetString().ShouldBe("@feedback:" + FeedbackId);
      entry.EnumerateObject().Select(static jsonProperty => jsonProperty.Name)
        .ShouldBe(["kind", "label", "text", "dataQa", "landmark", "route", "reference"]);
    }

    AskTagState askTagState = spaTestScope.Store.GetState<AskTagState>();
    askTagState.Attached.ShouldBeEmpty();
    askTagState.Sent.ShouldHaveSingleItem().ShouldBe(askTag);
    ChatMessage toolResultChatMessage = new(ChatRole.Tool, [new FunctionResultContent("call-1", "{}")]);
    await askTagChatClient.GetResponseAsync([typedChatMessage, toolResultChatMessage], requestedChatOptions);
    marked.ShouldBe(1);
    innerRecordingChatClient.Options[^1]!.Instructions.ShouldBe("instructions 1");
    innerRecordingChatClient.Requests[^1][^1].ShouldBeSameAs(toolResultChatMessage);

    using (JsonDocument contextJsonDocument = JsonDocument.Parse(PageAgentContext.Describe(spaTestScope.Store, Route)))
    {
      JsonElement entry = contextJsonDocument.RootElement.GetProperty("tags").EnumerateArray().ShouldHaveSingleItem();
      entry.GetProperty("reference").GetProperty("id").GetString().ShouldBe(FeedbackId);
    }

    AgentAskInstructions.Preface.ShouldContain("page_context.tags");
    await spaTestScope.Send(new AgentSurfaceState.NewConversationActionSet.Action());
    using (JsonDocument jsonDocument = JsonDocument.Parse(PageAgentContext.Describe(spaTestScope.Store, Route)))
    {
      jsonDocument.RootElement.GetProperty("tags").GetArrayLength().ShouldBe(0);
    }
  }

  public static async Task Keep_Chips_Attached_When_The_Request_Fails()
  {
    using TagSpa tagSpa = new(Administrator);
    using SpaTestScope spaTestScope = SpaTestScope.Create(tagSpa);
    await spaTestScope.Send(new AskTagState.ChooseActionSet.Action(Candidate("Card", "Your filings"), "/Feedback"));

    RecordingChatClient innerRecordingChatClient = new() { Fail = true };
    int marked = 0;
    using AskTagChatClient askTagChatClient = new
    (
      innerRecordingChatClient,
      () => spaTestScope.Store.GetState<AskTagState>().AttachedFor(0),
      async ids =>
      {
        marked++;
        await spaTestScope.Send(new AskTagState.MarkSentActionSet.Action(ids));
      }
    );
    ChatMessage typedChatMessage = new(ChatRole.User, "Why?");
    await Should.ThrowAsync<InvalidOperationException>(() => askTagChatClient.GetResponseAsync([typedChatMessage]));
    await Should.ThrowAsync<InvalidOperationException>(async () =>
    {
      await foreach (ChatResponseUpdate _ in askTagChatClient.GetStreamingResponseAsync([typedChatMessage]))
      {
      }
    });
    marked.ShouldBe(0);
    AskTagState askTagState = spaTestScope.Store.GetState<AskTagState>();
    askTagState.Attached.ShouldHaveSingleItem();
    askTagState.Sent.ShouldBeEmpty();

    AskTag firstAskTag = askTagState.Attached[0];
    await spaTestScope.Send(new AskTagState.ChooseActionSet.Action(Candidate("Card", "Late"), "/Feedback"));
    await spaTestScope.Send(new AskTagState.MarkSentActionSet.Action([firstAskTag.Id]));
    askTagState = spaTestScope.Store.GetState<AskTagState>();
    askTagState.Sent.ShouldHaveSingleItem().Id.ShouldBe(firstAskTag.Id);
    askTagState.Attached.ShouldHaveSingleItem().Label.ShouldBe("Late");
  }

  public static async Task Resolve_A_Picked_Feedback_Row_To_Its_Reference()
  {
    using TagSpa tagSpa = new(Administrator);
    using SpaTestScope spaTestScope = SpaTestScope.Create(tagSpa);

    IReadOnlyDictionary<string, object> mark = AskTagMark.Resource
    (
      AskTagMark.FeedbackRowKind,
      ListFeedback.ReferencePrefix,
      FeedbackId,
      "Dark theme broken"
    );
    string token = mark[AskTagMark.ReferenceAttribute].ShouldBeOfType<string>();
    token.ShouldBe("@feedback:" + FeedbackId);

    await spaTestScope.Send(new AskTagState.ChooseActionSet.Action(Row(token), Route));
    ResourceReferenceItem resourceReferenceItem = spaTestScope.Store.GetState<AskTagState>().Attached.ShouldHaveSingleItem().ResourceReferenceItem.ShouldNotBeNull();
    resourceReferenceItem.Token.ShouldBe("@feedback:" + FeedbackId);
    resourceReferenceItem.Prefix.ShouldBe(ListFeedback.ReferencePrefix);
    resourceReferenceItem.Id.ShouldBe(FeedbackId);
    resourceReferenceItem.IdTypeName.ShouldBe(ResourceReferenceRegistry.Find(ListFeedback.ReferencePrefix)!.IdTypeName);
    resourceReferenceItem.Label.ShouldBe("Dark theme broken");

    ResourceReferenceRegistry.Find(ListFeedback.ReferencePrefix).ShouldNotBeNull();
    ResourceReferenceRegistry.Find(ListMyFeedback.ReferencePrefix).ShouldNotBeNull();
  }

  public static async Task Never_Attach_What_The_User_Cannot_See()
  {
    using TagSpa tagSpa = new(Member);
    using SpaTestScope spaTestScope = SpaTestScope.Create(tagSpa);

    await spaTestScope.Send(new AskTagState.ChooseActionSet.Action(Row("@feedback:" + FeedbackId), "/Feedback"));
    spaTestScope.Store.GetState<AskTagState>().Attached.ShouldHaveSingleItem().ResourceReferenceItem.ShouldBeNull();

    await spaTestScope.Send(new AskTagState.ChooseActionSet.Action(Row("@my-feedback:" + FeedbackId) with { Label = "Mine" }, "/Feedback"));
    spaTestScope.Store.GetState<AskTagState>().Attached[^1].ResourceReferenceItem.ShouldNotBeNull().Token.ShouldBe("@my-feedback:" + FeedbackId);

    await spaTestScope.Send(new AskTagState.ChooseActionSet.Action(Row("@nope:" + FeedbackId) with { Label = "Nope" }, "/"));
    await spaTestScope.Send(new AskTagState.ChooseActionSet.Action(Row("feedback " + FeedbackId) with { Label = "Bad" }, "/"));
    await spaTestScope.Send(new AskTagState.ChooseActionSet.Action(Candidate("   ", "No kind"), "/"));
    AskTagState askTagState = spaTestScope.Store.GetState<AskTagState>();
    askTagState.Attached.Count.ShouldBe(4);
    askTagState.Attached.Single(static askTag => askTag.Label == "Nope").ResourceReferenceItem.ShouldBeNull();
    askTagState.Attached.Single(static askTag => askTag.Label == "Bad").ResourceReferenceItem.ShouldBeNull();
    askTagState.Attached.ShouldNotContain(static askTag => askTag.Label == "No kind");

    await spaTestScope.Send(new AskTagState.SessionChangedActionSet.Action(AskReferenceState.PrincipalIdOf(tagSpa.UserClaimsPrincipal)));
    await spaTestScope.Send(new AskTagState.ChooseActionSet.Action(Candidate("Card", "Kept"), "/"));
    await spaTestScope.Send(new AskTagState.SessionChangedActionSet.Action(AskReferenceState.PrincipalIdOf(tagSpa.UserClaimsPrincipal)));
    spaTestScope.Store.GetState<AskTagState>().Attached.ShouldNotBeEmpty();
    await spaTestScope.Send(new AskTagState.SessionChangedActionSet.Action(Guid.NewGuid().ToString()));
    askTagState = spaTestScope.Store.GetState<AskTagState>();
    askTagState.Attached.ShouldBeEmpty();
    askTagState.Sent.ShouldBeEmpty();
  }

  public static async Task Not_Render_A_Pickable_Mark_Inside_An_Unauthorized_Section()
  {
    string member = await RenderAdminSectionAsync(Member);
    member.ShouldNotContain(AskTagMark.KindAttribute);
    member.ShouldNotContain("Secret admin text");

    string administrator = await RenderAdminSectionAsync(Administrator);
    administrator.ShouldContain(AskTagMark.KindAttribute + "=\"" + AskTagMark.CardKind + "\"");
    administrator.ShouldContain(AskTagMark.LabelAttribute + "=\"Admin only\"");
    administrator.ShouldContain("Secret admin text");
  }
}
