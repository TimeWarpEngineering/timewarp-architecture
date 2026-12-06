#region Purpose
// Round-trip tests for the feedback contracts that carry FeedbackItemId: the route member, a list
// item, and the wire text of the typed id.
#endregion

#region Design
// FeedbackItemId is one type in web-ids, shared by the domain and the contracts. On the wire it is
// the Guid "D" string, the same text a raw Guid had, so the SPA, the agent tool schema (uuid
// string) and the route all agree. An empty id fails closed on read.
#endregion

namespace FeedbackContracts_;

internal class GetFeedback_Query_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<GetFeedback_Query_Should>();

  public static Task SerializeAndDeserialize_Including_Generated_RouteProperty()
  {
    GetFeedback.Query query = new() { FeedbackItemId = FeedbackItemId.New() };

    GetFeedback.Query parsedQuery = ContractSerialization.RoundTrip(query);

    parsedQuery.FeedbackItemId.ShouldBe(query.FeedbackItemId);
    return Task.CompletedTask;
  }

  public static Task Write_FeedbackItemId_As_Guid_String()
  {
    var feedbackItemId = FeedbackItemId.New();
    GetFeedback.Query query = new() { FeedbackItemId = feedbackItemId };

    JsonNode jsonNode = JsonNode.Parse(JsonSerializer.Serialize(query, ContractSerialization.JsonSerializerOptions)).ShouldNotBeNull();

    jsonNode["feedbackItemId"].ShouldNotBeNull().GetValue<string>().ShouldBe(feedbackItemId.Value.ToString("D"));
    return Task.CompletedTask;
  }

  public static Task Route_Carries_The_Guid_Constraint()
  {
    var feedbackItemId = FeedbackItemId.New();
    GetFeedback.Query query = new() { FeedbackItemId = feedbackItemId };

    query.GetRoute().ShouldBe($"api/feedback/{feedbackItemId.Value:D}");
    GetFeedback.Query.RouteTemplate.ShouldBe("api/feedback/{FeedbackItemId:guid}");
    return Task.CompletedTask;
  }

  public static Task Reject_Empty_FeedbackItemId_During_Deserialization()
  {
    const string json = """{"feedbackItemId":"00000000-0000-0000-0000-000000000000"}""";

    Should.Throw<JsonException>(() =>
      JsonSerializer.Deserialize<GetFeedback.Query>(json, ContractSerialization.JsonSerializerOptions));
    return Task.CompletedTask;
  }
}

internal class ListMyFeedback_Item_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ListMyFeedback_Item_Should>();

  public static Task SerializeAndDeserialize_Via_Constructor()
  {
    var feedbackItemId = FeedbackItemId.New();
    ListMyFeedback.Item item = new(
      feedbackItemId,
      $"/Feedback/{feedbackItemId.Value:D}",
      FeedbackKind.BugReport,
      "Printer jams",
      DateTimeOffset.Parse("2026-10-09T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture),
      FeedbackStatus.UnderReview);

    ListMyFeedback.Item parsedItem = ContractSerialization.RoundTrip(item);

    parsedItem.FeedbackItemId.ShouldBe(feedbackItemId);
    parsedItem.Title.ShouldBe("Printer jams");
    parsedItem.FeedbackStatus.ShouldBe(FeedbackStatus.UnderReview);
    return Task.CompletedTask;
  }
}
