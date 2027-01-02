#region Purpose
// Exercise real inbox correlation, local replay and storage isolation without a provider.
#endregion

namespace MailExplorer_;

using static PrincipalsAuthorization_.PrincipalsAuthorizationFixture;
using SendTestMail = TimeWarp.Architecture.Features.Admin.Mail.SendTestMail;
using Operation = TimeWarp.Architecture.Features.MailExplorer.Operation;

internal class MailExplorer_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<MailExplorer_Given_>();

  public static async Task Production_Should_Hide_Page_And_Omit_Session_Endpoint()
  {
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Production });
    webApplicationBuilder.WebHost.UseTestServer();
    MailCapture.Register(webApplicationBuilder.Services, webApplicationBuilder.Environment.EnvironmentName);
    await using WebApplication webApplication = webApplicationBuilder.Build();
    MailCapture.Map(webApplication);
    webApplication.MapGet(MailExplorer.Route, () => "page");
    await webApplication.StartAsync();
    webApplication.Services.GetService<MailCapture>().ShouldBeNull();
    ((IEndpointRouteBuilder)webApplication).DataSources.SelectMany(endpointDataSource => endpointDataSource.Endpoints)
      .OfType<RouteEndpoint>().Any(routeEndpoint => routeEndpoint.RoutePattern.RawText == MailExplorer.SessionPath).ShouldBeFalse();
    using HttpClient httpClient = webApplication.GetTestClient();
    using HttpResponseMessage pageHttpResponseMessage = await httpClient.GetAsync(MailExplorer.Route);
    pageHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    using HttpResponseMessage sessionHttpResponseMessage = await httpClient.PostAsJsonAsync(MailExplorer.SessionPath, new MailExplorer.Request(Operation.Start));
    sessionHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NotFound);
  }

  public static Task Capture_Should_Follow_The_Server_Circuit_And_Isolate_Administrators() =>
    CheckCaptureAsync();

  public static Task Capture_Should_Work_With_Tickets_Issued_Before_Mail_Explorer() =>
    CheckCaptureAsync(serviceCollection => serviceCollection.PostConfigure<CookieAuthenticationOptions>(
      IdentitySessionDefaults.Scheme, cookieAuthenticationOptions =>
      {
        Func<CookieSigningInContext, Task> signingIn = cookieAuthenticationOptions.Events.OnSigningIn;
        cookieAuthenticationOptions.Events.OnSigningIn = async cookieSigningInContext =>
        {
          await signingIn(cookieSigningInContext);
          cookieSigningInContext.Properties.Items.Remove("MailExplorer.Session").ShouldBeTrue();
        };
      }));

  private static async Task CheckCaptureAsync(Action<IServiceCollection>? configureWeb = null)
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(configureWeb, WebTestServerApplication.HttpOnlyServiceEndpoints);
    WebTestServerApplication webTestServerApplication = hostGraph.WebTestServerApplication!;
    IServiceProvider serviceProvider = webTestServerApplication.WebApplicationHost.ServiceProvider;
    (string cookie, PrincipalId ownerPrincipalId) = await MintIdentitySessionCookie(webTestServerApplication);
    (string otherCookie, PrincipalId otherPrincipalId) = await MintIdentitySessionCookie(webTestServerApplication);
    (string memberCookie, _) = await MintIdentitySessionCookie(webTestServerApplication);
    await using AsyncServiceScope asyncServiceScope = serviceProvider.CreateAsyncScope();
    await EnsureOnlyAdminsAsync(asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>(),
      asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalStore>(), ownerPrincipalId, otherPrincipalId);
    using HttpClient browserHttpClient = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false, CheckCertificateRevocationList = true })
      { BaseAddress = webTestServerApplication.HttpClient.BaseAddress };

    async Task<HttpResponseMessage> PostAsync(string? ticket, Operation operation, string? site = "same-origin", bool scoped = false)
    {
      using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, MailExplorer.SessionPath)
        { Content = JsonContent.Create(new MailExplorer.Request(operation)) };
      if (ticket is not null) httpRequestMessage.Headers.Add("Cookie", ticket);
      if (site is not null) httpRequestMessage.Headers.Add("Sec-Fetch-Site", site);
      if (scoped) httpRequestMessage.Headers.Add("X-Organization-Id", Guid.NewGuid().ToString());
      return await browserHttpClient.SendAsync(httpRequestMessage);
    }

    async Task<MailExplorer.View> ExchangeAsync(string ticket, Operation operation)
    {
      using HttpResponseMessage httpResponseMessage = await PostAsync(ticket, operation);
      httpResponseMessage.EnsureSuccessStatusCode();
      httpResponseMessage.Headers.CacheControl!.NoStore.ShouldBeTrue();
      return (await httpResponseMessage.Content.ReadFromJsonAsync<MailExplorer.View>())!;
    }

    using HttpResponseMessage anonymousHttpResponseMessage = await PostAsync(null, Operation.Start);
    anonymousHttpResponseMessage.StatusCode.ShouldBeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.Redirect);
    using HttpResponseMessage memberHttpResponseMessage = await PostAsync(memberCookie, Operation.Start);
    memberHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    using HttpResponseMessage missingHttpResponseMessage = await PostAsync(cookie, Operation.Start, null);
    missingHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    using HttpResponseMessage crossSiteHttpResponseMessage = await PostAsync(cookie, Operation.Start, "cross-site");
    crossSiteHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    using HttpResponseMessage organizationHttpResponseMessage = await PostAsync(cookie, Operation.Start, scoped: true);
    organizationHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    using HttpResponseMessage unknownHttpResponseMessage = await PostAsync(cookie, (Operation)99);
    unknownHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

    DefaultHttpContext circuitDefaultHttpContext = new();
    circuitDefaultHttpContext.Request.Headers.Cookie = cookie;
    circuitDefaultHttpContext.Request.Scheme = "https";
    circuitDefaultHttpContext.Request.Host = new HostString("demo.localhost");
    (await ExchangeAsync(cookie, Operation.Start)).Active.ShouldBeTrue();
    IHttpContextAccessor httpContextAccessor = serviceProvider.GetRequiredService<IHttpContextAccessor>();
    HttpContext? previousHttpContext = httpContextAccessor.HttpContext;
    try
    {
      httpContextAccessor.HttpContext = circuitDefaultHttpContext;
      using HttpClient namedHttpClient = serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient(ServiceNames.WebServiceName);
      using HttpResponseMessage sendHttpResponseMessage = await namedHttpClient.PostAsJsonAsync(SendTestMail.Command.RouteTemplate,
        new SendTestMail.Command { Recipient = "guest@example.org" });
      sendHttpResponseMessage.EnsureSuccessStatusCode();
    }
    finally
    {
      httpContextAccessor.HttpContext = previousHttpContext;
    }

    MailExplorer.View activeView = await ExchangeAsync(cookie, Operation.Start);
    activeView.Notice.ShouldBeNull();
    activeView.Messages.Single().To.ShouldBe("guest@example.org");
    (await ExchangeAsync(otherCookie, Operation.Read)).Active.ShouldBeFalse();
    (await ExchangeAsync(otherCookie, Operation.Start)).Messages.ShouldBeEmpty();
    (await ExchangeAsync(otherCookie, Operation.Clear)).Active.ShouldBeFalse();
    (await ExchangeAsync(cookie, Operation.Read)).Messages.Length.ShouldBe(1);
    (await ExchangeAsync(cookie, Operation.Clear)).Active.ShouldBeFalse();
    (await ExchangeAsync(cookie, Operation.Read)).Active.ShouldBeFalse();
    (await ExchangeAsync(cookie, Operation.Start)).Messages.ShouldBeEmpty();
  }

  public static async Task Capture_Should_Keep_Headers_And_Only_Attachment_Metadata()
  {
    MailSession mailSession = new();
    EmailMessage emailMessage = new("guest@example.org", "Demo", "Plain text", MailCategory.Transactional,
      "<img src='https://invalid.example'>", [new EmailAttachment("../file", "text/plain", [1, 2])],
      "reply@example.org", "<one@example.org>", "<previous@example.org>", ["<previous@example.org>"]);
    await mailSession.CaptureAsync(emailMessage, "no-reply@localhost", new(EmailSendStatus.Accepted, emailMessage.MessageId));
    MailExplorer.Message message = (await mailSession.ExecuteAsync(new(Operation.Read))).Messages.Single();
    message.Attachments.Single().ShouldContain("2 bytes");
    message.Html.ShouldBe(emailMessage.HtmlBody);
    message.ReplyTo.ShouldBe(emailMessage.ReplyTo);
    message.SimulationAddress.ShouldStartWith("reply+");
    message.InReplyTo.ShouldBe(emailMessage.InReplyTo);
    message.Outcome.ShouldBe("Accepted");
    MailSession otherMailSession = new();
    (await otherMailSession.ExecuteAsync(new(Operation.Read))).Messages.ShouldBeEmpty();
  }

  public static async Task Reply_Should_Require_Confirmation_And_Replay_Once()
  {
    MailSession mailSession = new();
    MailExplorer.Message parentMessage = (await mailSession.ExecuteAsync(new(Operation.Compose, Address: "demo@example.org",
      Subject: "Demo", Text: "Hello"))).Messages.Single();
    MailExplorer.Request request = new(Operation.Reply, parentMessage.Key, parentMessage.To, Text: "Reply");
    MailExplorer.Message replyMessage = (await mailSession.ExecuteAsync(request)).Messages[^1];
    replyMessage.InReplyTo.ShouldBe(parentMessage.MessageId);
    replyMessage.To.ShouldBe(parentMessage.SimulationAddress);
    replyMessage.Outcome.ShouldStartWith("BrowserConfirmation");
    MailExplorer.View view = await mailSession.ExecuteAsync(new(Operation.Replay, replyMessage.Key));
    view.Messages.Length.ShouldBe(2);
    view.Notice.ShouldStartWith("Duplicate");
    (await mailSession.ExecuteAsync(request with { InvalidToken = true })).Messages[^1].Outcome.ShouldStartWith("Rejected");
    MailSession otherMailSession = new();
    (await otherMailSession.ExecuteAsync(request)).Messages.ShouldBeEmpty();
  }
}
