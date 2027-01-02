#region Purpose
// HTTP proof that a feedback upload accepts an allow-listed media type other than JSON.
#endregion

#region Design
// FastEndpoints accepts only application/json on a POST request DTO. The host then selects
// its empty 415 endpoint before UploadFeedbackAttachmentEndpoint runs, which is what CI saw
// for notes.txt (text/plain, 21 bytes, 0-byte response). This posts through the real host
// with the file's own Content-Type. A new passkey account has feedback.file.self. The
// disallowed type stays on the host 415. The handler's magic-byte 415 is covered by the
// co-located Jaribu runfile. The client accepts the loopback dev certificate; CI runners
// do not trust it. The host runs over its own Postgres database (PostgresWebHost).
#endregion

namespace UploadFeedbackAttachmentEndpoint_;

using UploadFeedbackAttachment = TimeWarp.Architecture.Features.Feedback.UploadFeedbackAttachment;

internal class Accepts_
{
  private static readonly byte[] Png = Convert.FromBase64String(
    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;
  private static string? SessionCookie;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Accepts_>();

  public static async Task SetupOnce()
  {
    HostGraph = await PostgresWebHost.CreateWebAsync();
    (_, SessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
  }

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  public static async Task Startup_Should_AllowMissingBytesButRefuseAChangedStore()
  {
    IServiceProvider serviceProvider = WebTestServerApplication.WebApplicationHost.ServiceProvider;
    await using AsyncServiceScope asyncServiceScope = serviceProvider.CreateAsyncScope();
    PostgresDbContext postgresDbContext = asyncServiceScope.ServiceProvider.GetRequiredService<PostgresDbContext>();
    var feedbackAttachment = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackAttachment.Create(
      TimeWarp.Identity.PrincipalId.New(), "missing.txt", "text/plain", 1, DateTimeOffset.UtcNow);
    await new EfFeedbackAttachmentStore(postgresDbContext).AddAsync(feedbackAttachment);
    FeedbackBlobStartupCheck feedbackBlobStartupCheck = new(serviceProvider.GetRequiredService<IServiceScopeFactory>());
    await feedbackBlobStartupCheck.StartAsync(CancellationToken.None);

    ServiceCollection serviceCollection = new();
    serviceCollection.AddSingleton(postgresDbContext);
    serviceCollection.AddKeyedSingleton<IBlobStore>(FeedbackAttachmentContent.Slice,
      new FileBlobStore(FeedbackAttachmentContent.Slice, System.TimeProvider.System, Path.GetTempPath()));
    await using ServiceProvider changedServiceProvider = serviceCollection.BuildServiceProvider();
    FeedbackBlobStartupCheck changedFeedbackBlobStartupCheck = new(changedServiceProvider.GetRequiredService<IServiceScopeFactory>());
    await Should.ThrowAsync<InvalidOperationException>(() => changedFeedbackBlobStartupCheck.StartAsync(CancellationToken.None));
  }

  public static async Task TextPlain_Given_Notes()
  {
    (HttpStatusCode httpStatusCode, byte[] body) = await PostAsync(
      "notes.txt",
      new MediaTypeHeaderValue(FeedbackAttachmentRules.Text),
      "hello from the picker"u8.ToArray());

    httpStatusCode.ShouldBe(HttpStatusCode.OK);
    using JsonDocument jsonDocument = JsonDocument.Parse(body);
    jsonDocument.RootElement.GetProperty("fileName").GetString().ShouldBe("notes.txt");
    jsonDocument.RootElement.GetProperty("contentType").GetString().ShouldBe(FeedbackAttachmentRules.Text);
    jsonDocument.RootElement.GetProperty("size").GetInt64().ShouldBe(21);
  }

  public static async Task TextPlain_Given_Charset()
  {
    MediaTypeHeaderValue contentMediaTypeHeaderValue = new(FeedbackAttachmentRules.Text) { CharSet = "utf-8" };
    (HttpStatusCode httpStatusCode, byte[] body) = await PostAsync("notes.txt", contentMediaTypeHeaderValue, "hello"u8.ToArray());

    httpStatusCode.ShouldBe(HttpStatusCode.OK);
    using JsonDocument jsonDocument = JsonDocument.Parse(body);
    jsonDocument.RootElement.GetProperty("contentType").GetString().ShouldBe(FeedbackAttachmentRules.Text);
  }

  public static async Task Png_Given_Image()
  {
    (HttpStatusCode httpStatusCode, byte[] body) = await PostAsync(
      "shot.png",
      new MediaTypeHeaderValue(FeedbackAttachmentRules.Png),
      Png);

    httpStatusCode.ShouldBe(HttpStatusCode.OK);
    using JsonDocument jsonDocument = JsonDocument.Parse(body);
    jsonDocument.RootElement.GetProperty("contentType").GetString().ShouldBe(FeedbackAttachmentRules.Png);
  }

  public static async Task Svg_Given_DisallowedType_Should_BeEmpty415()
  {
    (HttpStatusCode httpStatusCode, byte[] body) = await PostAsync(
      "picture.svg",
      new MediaTypeHeaderValue("image/svg+xml"),
      "<svg xmlns='http://www.w3.org/2000/svg'/>"u8.ToArray());

    httpStatusCode.ShouldBe(HttpStatusCode.UnsupportedMediaType);
    body.Length.ShouldBe(0);
  }

  private static async Task<(HttpStatusCode Status, byte[] Body)> PostAsync(
    string fileName,
    MediaTypeHeaderValue contentMediaTypeHeaderValue,
    byte[] body)
  {
    SessionCookie.ShouldNotBeNull();
    using HttpClient httpClient = new(new HttpClientHandler
    {
      ServerCertificateCustomValidationCallback = (httpRequestMessage, _, _, sslPolicyErrors) =>
        sslPolicyErrors == System.Net.Security.SslPolicyErrors.None || httpRequestMessage.RequestUri?.IsLoopback == true
    })
    {
      BaseAddress = WebTestServerApplication.HttpClient.BaseAddress
    };
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, UploadFeedbackAttachment.Command.RouteTemplate);
    ByteArrayContent byteArrayContent = new(body);
    byteArrayContent.Headers.ContentType = contentMediaTypeHeaderValue;
    httpRequestMessage.Content = byteArrayContent;
    httpRequestMessage.Headers.TryAddWithoutValidation(FileUploadHeaders.FileName, Uri.EscapeDataString(fileName));
    httpRequestMessage.Headers.TryAddWithoutValidation("Cookie", SessionCookie);
    using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);
    byte[] responseBody = await httpResponseMessage.Content.ReadAsByteArrayAsync();
    if (httpResponseMessage.IsSuccessStatusCode)
    {
      using JsonDocument jsonDocument = JsonDocument.Parse(responseBody);
      using HttpRequestMessage downloadHttpRequestMessage = new(HttpMethod.Get, jsonDocument.RootElement.GetProperty("downloadPath").GetString());
      downloadHttpRequestMessage.Headers.TryAddWithoutValidation("Cookie", SessionCookie);
      using HttpResponseMessage downloadHttpResponseMessage = await httpClient.SendAsync(downloadHttpRequestMessage);
      downloadHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      downloadHttpResponseMessage.Content.Headers.ContentDisposition!.DispositionType.ShouldBe(
        contentMediaTypeHeaderValue.MediaType == FeedbackAttachmentRules.Png ? "inline" : "attachment");
      downloadHttpResponseMessage.Headers.GetValues("X-Content-Type-Options").Single().ShouldBe("nosniff");
    }

    return (httpResponseMessage.StatusCode, responseBody);
  }
}
