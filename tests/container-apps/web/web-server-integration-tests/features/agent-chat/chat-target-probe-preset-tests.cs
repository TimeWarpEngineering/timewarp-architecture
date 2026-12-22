#region Purpose
// The chat target probe talks to each provider preset the way that provider expects, and maps a provider 4xx to a provider problem instead of "could not be reached".
#endregion

#region Design
// ScriptedHandler answers a queue of responses and records every request's URL and headers, so
// preset tests can check the anthropic-version header, OpenRouter's /key validate URL, Anthropic's
// limit and after_id paging, and Gemini's models/ prefix. ThrowingHandler's TaskCanceledException
// stands in for the probe's own budget timeout without waiting ten seconds. Nothing asserted
// contains the submitted key.
#endregion

namespace ChatTargetProbePreset_;

internal class ChatTargetProbePreset_Given_
{
  private const string Secret = "sk-ant-probe-key-613-zzzz";

  private const string OtherEndpoint = "https://llm.example.test/openai/v1";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ChatTargetProbePreset_Given_>();

  private const string AnthropicEndpoint = "https://api.anthropic.com/v1";

  private const string OpenRouterEndpoint = "https://openrouter.ai/api/v1";

  private const string GeminiEndpoint = "https://generativelanguage.googleapis.com/v1beta/openai";

  [Input("https://api.x.ai/v1")]
  [Input("https://api.openai.com/v1")]
  [Input("https://api.groq.com/openai/v1")]
  [Input("https://api.mistral.ai/v1")]
  [Input("https://api.deepseek.com/v1")]
  [Input("https://generativelanguage.googleapis.com/v1beta/openai")]
  public static async Task Plain_Presets_Validate_Against_Models_With_Bearer_Only(string endpoint)
  {
    ScriptedHandler scriptedHandler = new((HttpStatusCode.OK, "{}"));
    await using ServiceProvider serviceProvider = Build(scriptedHandler);
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<bool, SharedProblemDetails> result = await chatTargetProbe.ValidateAsync(endpoint, Secret, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    scriptedHandler.Requests.Count.ShouldBe(1);
    scriptedHandler.Requests[0].Uri.ShouldBe(new Uri(endpoint + "/models"));
    scriptedHandler.Requests[0].Authorization.ShouldBe("Bearer " + Secret);
    scriptedHandler.Requests[0].AnthropicVersion.ShouldBeNull();
  }

  public static async Task Anthropic_Validate_Sends_The_Version_Header()
  {
    ScriptedHandler scriptedHandler = new((HttpStatusCode.OK, "{}"));
    await using ServiceProvider serviceProvider = Build(scriptedHandler);
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<bool, SharedProblemDetails> result = await chatTargetProbe.ValidateAsync(AnthropicEndpoint, Secret, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    scriptedHandler.Requests[0].Uri.ShouldBe(new Uri(AnthropicEndpoint + "/models"));
    scriptedHandler.Requests[0].Authorization.ShouldBe("Bearer " + Secret);
    scriptedHandler.Requests[0].AnthropicVersion.ShouldBe(ChatTargetProviders.AnthropicVersion);
  }

  public static async Task Anthropic_List_Asks_For_A_Large_Page_And_Follows_After_Id()
  {
    ScriptedHandler scriptedHandler = new(
      (HttpStatusCode.OK, """{"data":[{"id":"claude-b"},{"id":"claude-a"}],"has_more":true,"last_id":"claude-a"}"""),
      (HttpStatusCode.OK, """{"data":[{"id":"claude-c"},{"id":"claude-b"}],"has_more":false,"last_id":"claude-b"}"""));
    await using ServiceProvider serviceProvider = Build(scriptedHandler);
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<ChatTargetModelList, SharedProblemDetails> result =
      await chatTargetProbe.ListModelsAsync(AnthropicEndpoint + "/", Secret, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    result.AsT0.Message.ShouldBeNull();
    result.AsT0.Models.ShouldBe(["claude-a", "claude-b", "claude-c"]);
    scriptedHandler.Requests.Count.ShouldBe(2);
    scriptedHandler.Requests[0].Uri.ShouldBe(new Uri(AnthropicEndpoint + "/models?limit=1000"));
    scriptedHandler.Requests[1].Uri.ShouldBe(new Uri(AnthropicEndpoint + "/models?limit=1000&after_id=claude-a"));
    scriptedHandler.Requests.ShouldAllBe(recordedRequest => recordedRequest.AnthropicVersion == ChatTargetProviders.AnthropicVersion);
    scriptedHandler.Requests.ShouldAllBe(recordedRequest => !recordedRequest.Uri!.ToString().Contains(Secret));
  }

  public static async Task Anthropic_List_Stops_At_The_Page_Cap()
  {
    (HttpStatusCode, string)[] pages = [.. Enumerable.Range(0, ChatTargetProbe.MaxListPages + 2)
      .Select(static index => (HttpStatusCode.OK, "{\"data\":[{\"id\":\"m" + index + "\"}],\"has_more\":true,\"last_id\":\"m" + index + "\"}"))];
    ScriptedHandler scriptedHandler = new(pages);
    await using ServiceProvider serviceProvider = Build(scriptedHandler);
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<ChatTargetModelList, SharedProblemDetails> result =
      await chatTargetProbe.ListModelsAsync(AnthropicEndpoint, Secret, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    result.AsT0.Models.Count.ShouldBe(ChatTargetProbe.MaxListPages);
    scriptedHandler.Requests.Count.ShouldBe(ChatTargetProbe.MaxListPages);
  }

  public static async Task Plain_List_Does_Not_Follow_Has_More()
  {
    ScriptedHandler scriptedHandler = new(
      (HttpStatusCode.OK, """{"data":[{"id":"grok-4.7"}],"has_more":true,"last_id":"grok-4.7"}"""));
    await using ServiceProvider serviceProvider = Build(scriptedHandler);
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<ChatTargetModelList, SharedProblemDetails> result =
      await chatTargetProbe.ListModelsAsync(OtherEndpoint, Secret, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    result.AsT0.Models.ShouldBe(["grok-4.7"]);
    scriptedHandler.Requests.Count.ShouldBe(1);
    scriptedHandler.Requests[0].Uri.ShouldBe(new Uri("https://llm.example.test/openai/v1/models"));
  }

  public static async Task OpenRouter_Validates_Against_The_Authenticated_Key_Route()
  {
    ScriptedHandler scriptedHandler = new((HttpStatusCode.Unauthorized, """{"error":{"message":"User not found.","code":401}}"""));
    await using ServiceProvider serviceProvider = Build(scriptedHandler);
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<bool, SharedProblemDetails> result = await chatTargetProbe.ValidateAsync(OpenRouterEndpoint, Secret, CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    result.AsT1.Title.ShouldBe("The provider rejected the API key");
    result.AsT1.Detail!.ShouldContain("User not found.");
    scriptedHandler.Requests[0].Uri.ShouldBe(new Uri(OpenRouterEndpoint + "/key"));
    scriptedHandler.Requests[0].Authorization.ShouldBe("Bearer " + Secret);
  }

  public static async Task OpenRouter_List_Still_Uses_Models()
  {
    ScriptedHandler scriptedHandler = new((HttpStatusCode.OK, """{"data":[{"id":"openai/gpt-5"}]}"""));
    await using ServiceProvider serviceProvider = Build(scriptedHandler);
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<ChatTargetModelList, SharedProblemDetails> result =
      await chatTargetProbe.ListModelsAsync(OpenRouterEndpoint, Secret, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    result.AsT0.Models.ShouldBe(["openai/gpt-5"]);
    scriptedHandler.Requests[0].Uri.ShouldBe(new Uri(OpenRouterEndpoint + "/models"));
  }

  public static async Task Gemini_List_Strips_The_Models_Prefix()
  {
    ScriptedHandler scriptedHandler = new(
      (HttpStatusCode.OK, """{"data":[{"id":"models/gemini-2.5-flash"},{"id":"gemini-2.5-flash"},{"id":"models/gemini-2.5-pro"}]}"""));
    await using ServiceProvider serviceProvider = Build(scriptedHandler);
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<ChatTargetModelList, SharedProblemDetails> result =
      await chatTargetProbe.ListModelsAsync(GeminiEndpoint, Secret, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    result.AsT0.Models.ShouldBe(["gemini-2.5-flash", "gemini-2.5-pro"]);
  }

  public static async Task Other_List_Keeps_A_Models_Prefix()
  {
    ScriptedHandler scriptedHandler = new((HttpStatusCode.OK, """{"data":[{"id":"models/local-1"}]}"""));
    await using ServiceProvider serviceProvider = Build(scriptedHandler);
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<ChatTargetModelList, SharedProblemDetails> result =
      await chatTargetProbe.ListModelsAsync(OtherEndpoint, Secret, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    result.AsT0.Models.ShouldBe(["models/local-1"]);
  }

  [Input(400)]
  [Input(422)]
  [Input(429)]
  public static async Task Validate_4xx_Is_A_Provider_Refusal_With_The_Scrubbed_Message(int status)
  {
    const string body = """{"code":"invalid-argument","error":"Incorrect API key provided: """ + Secret + "\nsee docs\"}";
    await using ServiceProvider serviceProvider = Build(new ScriptedHandler(((HttpStatusCode)status, body)));
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<bool, SharedProblemDetails> result = await chatTargetProbe.ValidateAsync(OtherEndpoint, Secret, CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    result.AsT1.Status.ShouldBe(400);
    result.AsT1.Title.ShouldBe("The provider refused the request");
    result.AsT1.Title!.ShouldNotContain("could not be reached");
    result.AsT1.Detail!.ShouldContain("Incorrect API key provided: [redacted]");
    result.AsT1.Detail!.ShouldNotContain(Secret);
    result.AsT1.Detail!.ShouldNotContain("\n");
  }

  public static async Task Validate_404_Is_A_Provider_Refusal()
  {
    await using ServiceProvider serviceProvider = Build(new ScriptedHandler((HttpStatusCode.NotFound, "")));
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<bool, SharedProblemDetails> result = await chatTargetProbe.ValidateAsync(OtherEndpoint, Secret, CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    result.AsT1.Title.ShouldBe("The provider refused the request");
    result.AsT1.Detail.ShouldBe("The provider refused the request.");
  }

  public static async Task List_400_Is_A_Provider_Refusal_With_The_Scrubbed_Message()
  {
    const string body = """{"type":"error","error":{"type":"invalid_request_error","message":"anthropic-version: header is required"}}""";
    await using ServiceProvider serviceProvider = Build(new ScriptedHandler((HttpStatusCode.BadRequest, body)));
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<ChatTargetModelList, SharedProblemDetails> result =
      await chatTargetProbe.ListModelsAsync(OtherEndpoint, Secret, CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    result.AsT1.Status.ShouldBe(400);
    result.AsT1.Title.ShouldBe("The provider refused the request");
    result.AsT1.Detail!.ShouldContain("anthropic-version: header is required");
  }

  [Input(401)]
  [Input(403)]
  public static async Task List_401_And_403_Are_Key_Rejections(int status)
  {
    await using ServiceProvider serviceProvider = Build(new ScriptedHandler(((HttpStatusCode)status, "bad key " + Secret)));
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<ChatTargetModelList, SharedProblemDetails> result =
      await chatTargetProbe.ListModelsAsync(OtherEndpoint, Secret, CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    result.AsT1.Title.ShouldBe("The provider rejected the API key");
    result.AsT1.Detail.ShouldBe("bad key [redacted]");
  }

  [Input(500)]
  [Input(502)]
  [Input(503)]
  public static async Task Server_Errors_Are_Unreachable(int status)
  {
    await using ServiceProvider serviceProvider = Build(new ScriptedHandler(((HttpStatusCode)status, "upstream " + Secret)));
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<bool, SharedProblemDetails> validated = await chatTargetProbe.ValidateAsync(OtherEndpoint, Secret, CancellationToken.None);
    OneOf<ChatTargetModelList, SharedProblemDetails> listed =
      await chatTargetProbe.ListModelsAsync(OtherEndpoint, Secret, CancellationToken.None);

    validated.IsT1.ShouldBeTrue();
    validated.AsT1.Status.ShouldBe(503);
    validated.AsT1.Detail.ShouldBe("The provider could not be reached. Nothing was saved.");
    listed.IsT1.ShouldBeTrue();
    listed.AsT1.Status.ShouldBe(503);
    listed.AsT1.Detail.ShouldBe(ChatTargetModelListCopy.Unreachable);
  }

  public static async Task A_Timeout_The_Caller_Did_Not_Ask_For_Is_Unreachable()
  {
    await using ServiceProvider serviceProvider = Build(new ThrowingHandler(new TaskCanceledException("budget")));
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<bool, SharedProblemDetails> validated = await chatTargetProbe.ValidateAsync(OtherEndpoint, Secret, CancellationToken.None);
    OneOf<ChatTargetModelList, SharedProblemDetails> listed =
      await chatTargetProbe.ListModelsAsync(OtherEndpoint, Secret, CancellationToken.None);

    validated.IsT1.ShouldBeTrue();
    validated.AsT1.Status.ShouldBe(503);
    listed.IsT1.ShouldBeTrue();
    listed.AsT1.Detail.ShouldBe(ChatTargetModelListCopy.Unreachable);
  }

  public static async Task List_Not_Implemented_Is_Manual_Entry()
  {
    await using ServiceProvider serviceProvider = Build(new ScriptedHandler((HttpStatusCode.NotImplemented, "")));
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<ChatTargetModelList, SharedProblemDetails> result =
      await chatTargetProbe.ListModelsAsync(OtherEndpoint, Secret, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    result.AsT0.Message.ShouldBe(ChatTargetModelListCopy.NotSupported);
  }

  private static ServiceProvider Build(HttpMessageHandler stubHttpMessageHandler)
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddHttpClient(ChatTargetProbe.HttpClientName)
      .ConfigurePrimaryHttpMessageHandler(() => stubHttpMessageHandler);
    serviceCollection.AddSingleton<IChatTargetProbe, ChatTargetProbe>();
    return serviceCollection.BuildServiceProvider();
  }

  private sealed class ScriptedHandler(params (HttpStatusCode HttpStatusCode, string Body)[] responses) : HttpMessageHandler
  {
    private int Next;

    public List<RecordedRequest> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(
      HttpRequestMessage request,
      CancellationToken cancellationToken)
    {
      cancellationToken.ThrowIfCancellationRequested();
      string? anthropicVersion = request.Headers.TryGetValues("anthropic-version", out IEnumerable<string>? values)
        ? string.Join(",", values)
        : null;
      Requests.Add(new RecordedRequest(request.RequestUri, request.Headers.Authorization?.ToString(), anthropicVersion));
      (HttpStatusCode httpStatusCode, string body) = responses[Math.Min(Next, responses.Length - 1)];
      Next++;
      return Task.FromResult(new HttpResponseMessage(httpStatusCode) { Content = new StringContent(body) });
    }
  }

  private sealed record RecordedRequest(Uri? Uri, string? Authorization, string? AnthropicVersion);

  private sealed class ThrowingHandler(Exception exception) : HttpMessageHandler
  {
    protected override Task<HttpResponseMessage> SendAsync(
      HttpRequestMessage request,
      CancellationToken cancellationToken) =>
      throw exception;
  }
}
