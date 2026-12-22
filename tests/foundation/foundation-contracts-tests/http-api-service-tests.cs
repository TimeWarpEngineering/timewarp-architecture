#region Purpose
// Verifies HttpApiService transport: success, 204, problem, cancel, Head, Stream, bearer header.
#endregion

namespace TimeWarp.Architecture.Foundation.Contracts.Tests;

internal class HttpApiService_GetResponse
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<HttpApiService_GetResponse>();

  private sealed class GetRequest : IApiRequest
  {
    public string GetRoute() => "/api/sample";
    public HttpVerb GetHttpVerb() => HttpVerb.Get;
  }

  private sealed class HeadRequest : IApiRequest
  {
    public string GetRoute() => "/api/sample";
    public HttpVerb GetHttpVerb() => HttpVerb.Head;
  }

  private sealed class GetWithQueryRequest : IApiRequest, IQueryStringRouteProvider
  {
    public string GetRoute() => "/api/items";
    public HttpVerb GetHttpVerb() => HttpVerb.Get;
    public string GetRouteWithQueryString() => "/api/items?q=alpha";
  }

  private sealed class SampleDto
  {
    public string Name { get; set; } = "";
  }

  private sealed class RecordingHandler : HttpMessageHandler
  {
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Responder;

    public HttpRequestMessage? LastHttpRequestMessage { get; private set; }

    public RecordingHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
    {
      Responder = responder;
    }

    public RecordingHandler(HttpResponseMessage httpResponseMessage)
      : this((_, _) => Task.FromResult(httpResponseMessage))
    {
    }

    protected override Task<HttpResponseMessage> SendAsync
    (
      HttpRequestMessage request,
      CancellationToken cancellationToken
    )
    {
      LastHttpRequestMessage = request;
      return Responder(request, cancellationToken);
    }
  }

  private static HttpApiService CreateService
  (
    HttpMessageHandler httpMessageHandler,
    Func<CancellationToken, Task<string?>>? acquireBearerTokenAsync = null
  )
  {
    HttpClient httpClient = new(httpMessageHandler) { BaseAddress = new Uri("https://example.test/") };
    return new HttpApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, acquireBearerTokenAsync);
  }

  private static HttpResponseMessage JsonResponse(HttpStatusCode httpStatusCode, object body)
  {
    string json = JsonSerializer.Serialize(body, ContractSerializationDefaults.JsonSerializerOptions);
    return new HttpResponseMessage(httpStatusCode)
    {
      Content = new StringContent(json, Encoding.UTF8, "application/json")
    };
  }

  public static async Task Returns_typed_response_on_success()
  {
    RecordingHandler recordingHandler = new(JsonResponse(HttpStatusCode.OK, new SampleDto { Name = "ok" }));
    HttpApiService httpApiService = CreateService(recordingHandler);

    OneOf<SampleDto, FileResponse, SharedProblemDetails> result =
      await httpApiService.GetResponse<SampleDto>(new GetRequest(), CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    result.AsT0.Name.ShouldBe("ok");
    recordingHandler.LastHttpRequestMessage.ShouldNotBeNull();
    recordingHandler.LastHttpRequestMessage!.Method.ShouldBe(HttpMethod.Get);
    recordingHandler.LastHttpRequestMessage.RequestUri!.PathAndQuery.ShouldBe("/api/sample");
  }

  public static async Task Uses_query_string_route_for_get()
  {
    RecordingHandler recordingHandler = new(JsonResponse(HttpStatusCode.OK, new SampleDto { Name = "q" }));
    HttpApiService httpApiService = CreateService(recordingHandler);

    await httpApiService.GetResponse<SampleDto>(new GetWithQueryRequest(), CancellationToken.None);

    recordingHandler.LastHttpRequestMessage.ShouldNotBeNull();
    recordingHandler.LastHttpRequestMessage!.RequestUri!.PathAndQuery.ShouldBe("/api/items?q=alpha");
  }

  public static async Task Maps_204_to_shared_problem_details()
  {
    RecordingHandler recordingHandler = new(new HttpResponseMessage(HttpStatusCode.NoContent));
    HttpApiService httpApiService = CreateService(recordingHandler);

    OneOf<SampleDto, FileResponse, SharedProblemDetails> result =
      await httpApiService.GetResponse<SampleDto>(new GetRequest(), CancellationToken.None);

    result.IsT2.ShouldBeTrue();
    SharedProblemDetails sharedProblemDetails = result.AsT2;
    sharedProblemDetails.Status.ShouldBe((int)HttpStatusCode.NoContent);
    sharedProblemDetails.Title.ShouldBe("No Content");
  }

  public static async Task Maps_problem_json_to_shared_problem_details()
  {
    SharedProblemDetails bodySharedProblemDetails = new()
    {
      Title = "Bad Request",
      Status = 400,
      Detail = "invalid"
    };
    RecordingHandler recordingHandler = new(JsonResponse(HttpStatusCode.BadRequest, bodySharedProblemDetails));
    HttpApiService httpApiService = CreateService(recordingHandler);

    OneOf<SampleDto, FileResponse, SharedProblemDetails> result =
      await httpApiService.GetResponse<SampleDto>(new GetRequest(), CancellationToken.None);

    result.IsT2.ShouldBeTrue();
    SharedProblemDetails sharedProblemDetails = result.AsT2;
    sharedProblemDetails.Status.ShouldBe(400);
    sharedProblemDetails.Title.ShouldBe("Bad Request");
    sharedProblemDetails.Detail.ShouldBe("invalid");
  }

  public static async Task Synthesizes_problem_when_error_body_is_not_json()
  {
    RecordingHandler recordingHandler = new(
      new HttpResponseMessage(HttpStatusCode.InternalServerError)
      {
        Content = new StringContent("not-json", Encoding.UTF8, "text/plain")
      });
    HttpApiService httpApiService = CreateService(recordingHandler);

    OneOf<SampleDto, FileResponse, SharedProblemDetails> result =
      await httpApiService.GetResponse<SampleDto>(new GetRequest(), CancellationToken.None);

    result.IsT2.ShouldBeTrue();
    SharedProblemDetails sharedProblemDetails = result.AsT2;
    sharedProblemDetails.Status.ShouldBe(500);
    sharedProblemDetails.Title.ShouldBe(HttpApiService.UnhandledErrorTitle);
  }

  public static async Task Synthesizes_unauthorized_when_401_body_is_empty()
  {
    RecordingHandler recordingHandler = new(new HttpResponseMessage(HttpStatusCode.Unauthorized));
    HttpApiService httpApiService = CreateService(recordingHandler);

    OneOf<SampleDto, FileResponse, SharedProblemDetails> result =
      await httpApiService.GetResponse<SampleDto>(new GetRequest(), CancellationToken.None);

    result.IsT2.ShouldBeTrue();
    SharedProblemDetails sharedProblemDetails = result.AsT2;
    sharedProblemDetails.Status.ShouldBe(401);
    sharedProblemDetails.Title.ShouldBe("Unauthorized");
    sharedProblemDetails.Detail.ShouldBe("Authentication is required.");
  }

  public static async Task Synthesizes_forbidden_when_403_body_is_empty()
  {
    RecordingHandler recordingHandler = new(new HttpResponseMessage(HttpStatusCode.Forbidden));
    HttpApiService httpApiService = CreateService(recordingHandler);

    OneOf<SampleDto, FileResponse, SharedProblemDetails> result =
      await httpApiService.GetResponse<SampleDto>(new GetRequest(), CancellationToken.None);

    result.IsT2.ShouldBeTrue();
    SharedProblemDetails sharedProblemDetails = result.AsT2;
    sharedProblemDetails.Status.ShouldBe(403);
    sharedProblemDetails.Title.ShouldBe("Forbidden");
    sharedProblemDetails.Detail.ShouldBe("You do not have permission to perform this action.");
  }

  public static async Task Maps_cancellation_to_499_problem()
  {
    RecordingHandler recordingHandler = new((_, cancellationToken) =>
    {
      cancellationToken.ThrowIfCancellationRequested();
      return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
    });
    HttpApiService httpApiService = CreateService(recordingHandler);
    using CancellationTokenSource cancellationTokenSource = new();
    await cancellationTokenSource.CancelAsync();

    OneOf<SampleDto, FileResponse, SharedProblemDetails> result =
      await httpApiService.GetResponse<SampleDto>(new GetRequest(), cancellationTokenSource.Token);

    result.IsT2.ShouldBeTrue();
    SharedProblemDetails sharedProblemDetails = result.AsT2;
    sharedProblemDetails.Status.ShouldBe(499);
    sharedProblemDetails.Title.ShouldBe("Operation Cancelled");
  }

  public static async Task Throws_not_supported_for_head()
  {
    RecordingHandler recordingHandler = new(new HttpResponseMessage(HttpStatusCode.OK));
    HttpApiService httpApiService = CreateService(recordingHandler);

    NotSupportedException notSupportedException = await Should.ThrowAsync<NotSupportedException>
    (
      () => httpApiService.GetResponse<SampleDto>(new HeadRequest(), CancellationToken.None)
    );

    notSupportedException.Message.ShouldContain("Head");
  }

  public static async Task Returns_file_response_for_stream_tresponse()
  {
    byte[] bytes = "hello-file"u8.ToArray();
    HttpResponseMessage httpResponseMessage = new(HttpStatusCode.OK)
    {
      Content = new ByteArrayContent(bytes)
    };
    httpResponseMessage.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
    httpResponseMessage.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment")
    {
      FileName = "report.bin"
    };
    RecordingHandler recordingHandler = new(httpResponseMessage);
    HttpApiService httpApiService = CreateService(recordingHandler);

    OneOf<Stream, FileResponse, SharedProblemDetails> result =
      await httpApiService.GetResponse<Stream>(new GetRequest(), CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    FileResponse fileResponse = result.AsT1;
    fileResponse.FileName.ShouldBe("report.bin");
    fileResponse.ContentType.ShouldBe("application/octet-stream");
    using StreamReader streamReader = new(fileResponse.FileStream);
    (await streamReader.ReadToEndAsync()).ShouldBe("hello-file");
  }

  public static async Task Sets_bearer_header_when_acquire_returns_token()
  {
    RecordingHandler recordingHandler = new(JsonResponse(HttpStatusCode.OK, new SampleDto { Name = "authed" }));
    HttpApiService httpApiService = CreateService(
      recordingHandler,
      acquireBearerTokenAsync: _ => Task.FromResult<string?>("test-token-123"));

    await httpApiService.GetResponse<SampleDto>(new GetRequest(), CancellationToken.None);

    recordingHandler.LastHttpRequestMessage.ShouldNotBeNull();
    recordingHandler.LastHttpRequestMessage!.Headers.Authorization.ShouldNotBeNull();
    recordingHandler.LastHttpRequestMessage.Headers.Authorization!.Scheme.ShouldBe("Bearer");
    recordingHandler.LastHttpRequestMessage.Headers.Authorization.Parameter.ShouldBe("test-token-123");
  }

  public static async Task Does_not_set_bearer_when_acquire_returns_null()
  {
    RecordingHandler recordingHandler = new(JsonResponse(HttpStatusCode.OK, new SampleDto { Name = "anon" }));
    HttpApiService httpApiService = CreateService(
      recordingHandler,
      acquireBearerTokenAsync: _ => Task.FromResult<string?>(null));

    await httpApiService.GetResponse<SampleDto>(new GetRequest(), CancellationToken.None);

    recordingHandler.LastHttpRequestMessage.ShouldNotBeNull();
    recordingHandler.LastHttpRequestMessage!.Headers.Authorization.ShouldBeNull();
  }

  public static async Task Does_not_set_bearer_when_acquire_is_null()
  {
    RecordingHandler recordingHandler = new(JsonResponse(HttpStatusCode.OK, new SampleDto { Name = "none" }));
    HttpApiService httpApiService = CreateService(recordingHandler, acquireBearerTokenAsync: null);

    await httpApiService.GetResponse<SampleDto>(new GetRequest(), CancellationToken.None);

    recordingHandler.LastHttpRequestMessage.ShouldNotBeNull();
    recordingHandler.LastHttpRequestMessage!.Headers.Authorization.ShouldBeNull();
  }

  public static async Task Posts_file_upload_as_raw_body_and_file_name_header()
  {
    byte[] payload = "hello notes"u8.ToArray();
    byte[] captured = [];
    RecordingHandler recordingHandler = new(async (httpRequestMessage, cancellationToken) =>
    {
      captured = httpRequestMessage.Content is null
        ? []
        : await httpRequestMessage.Content.ReadAsByteArrayAsync(cancellationToken);
      return JsonResponse(HttpStatusCode.OK, new SampleDto { Name = "stored" });
    });
    HttpApiService httpApiService = CreateService(recordingHandler);
    await using MemoryStream bodyMemoryStream = new(payload);

    OneOf<SampleDto, FileResponse, SharedProblemDetails> result = await httpApiService.GetResponse<SampleDto>(
      new FilePostRequest(bodyMemoryStream, "my notes.txt", "text/plain"),
      CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    result.AsT0.Name.ShouldBe("stored");
    recordingHandler.LastHttpRequestMessage.ShouldNotBeNull();
    recordingHandler.LastHttpRequestMessage!.Method.ShouldBe(HttpMethod.Post);
    recordingHandler.LastHttpRequestMessage.Content.ShouldNotBeNull();
    recordingHandler.LastHttpRequestMessage.Content!.Headers.ContentType.ShouldNotBeNull();
    recordingHandler.LastHttpRequestMessage.Content.Headers.ContentType!.MediaType.ShouldBe("text/plain");
    recordingHandler.LastHttpRequestMessage.Content.Headers.ContentType.CharSet.ShouldBeNull();
    recordingHandler.LastHttpRequestMessage.Headers.GetValues(FileUploadHeaders.FileName).ShouldBe(["my%20notes.txt"]);
    captured.ShouldBe(payload);
  }

  private sealed class FilePostRequest : IFileUploadRequest
  {
    public FilePostRequest(Stream contentStream, string fileName, string contentType)
    {
      ContentStream = contentStream;
      FileName = fileName;
      ContentType = contentType;
    }

    public Stream ContentStream { get; }
    public string FileName { get; }
    public string ContentType { get; }
    public string GetRoute() => "/api/feedback/attachments";
    public HttpVerb GetHttpVerb() => HttpVerb.Post;
  }
}
