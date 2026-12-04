#region Purpose
// Integration tests for the browser-facing sign-out: antiforgery-validated form POST
// clears the identity-session cookie in the BROWSER jar and 303s to /Login, in every render mode.
#endregion

#region Design
// Real HTTP through the ASP.NET pipeline with a per-test "browser": HttpClientHandler +
// CookieContainer (applies Set-Cookie exactly like a browser jar) and AllowAutoRedirect=false so
// the 303 and the protected-page 302 are observable. The flow mirrors sign-out.ts: GET the
// antiforgery token (sets the antiforgery cookie in the jar), then POST the form field.
// Server render mode: under InteractiveServer the old SPA path POSTed EndBrowserSession from the
// circuit through the named loopback HttpClient (IdentitySessionCookieForwardingHandler forwards
// the browser Cookie). Server_Mode_* reproduces that hop with the real forwarding handler over a
// circuit-like HttpContext and asserts the difference that is the bug: the loopback response
// carries the expired Set-Cookie, yet the browser jar still holds a valid session; the browser
// form POST then clears the jar and the session is anonymous. Cookie auth is stateless, so only
// the browser-visible cookie decides the outcome — that is what these facts pin.
#endregion

namespace SignOutBrowserSession_;

using EndBrowserSession = TimeWarp.Architecture.Features.Identity.EndBrowserSession;
using GetCurrentSession = TimeWarp.Architecture.Features.Identity.GetCurrentSession;

internal class SignOut_
{
  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;
  private static Uri BaseUri => WebTestServerApplication.HttpClient.BaseAddress
    ?? throw new InvalidOperationException("Web HttpClient BaseAddress is null.");

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SignOut_>();

  public static async Task SetupOnce()
  {
#if(api)
    HostGraph = await HostGraphFactory.CreateWebWithApiAsync();
#else
    HostGraph = await HostGraphFactory.CreateWebAsync();
#endif
  }

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  public static async Task Clears_Browser_Cookie_And_Redirects_To_Login()
  {
    (_, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    CookieContainer jarCookieContainer = CreateJar(sessionCookie);
    using HttpClient browserHttpClient = CreateBrowser(jarCookieContainer);

    (await IsAuthenticatedAsync(browserHttpClient)).ShouldBeTrue("Precondition: minted session is signed in.");

    HttpResponseMessage httpResponseMessage = await PostSignOutFormAsync(browserHttpClient);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.SeeOther);
    httpResponseMessage.Headers.Location.ShouldNotBeNull();
    httpResponseMessage.Headers.Location!.OriginalString.ShouldBe(SignOutBrowserSession.RedirectPath);
    httpResponseMessage.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookies).ShouldBeTrue();
    setCookies!.ShouldContain(
      value => value.StartsWith(IdentitySessionDefaults.CookieName + "=", StringComparison.Ordinal)
        && value.Contains("expires=Thu, 01 Jan 1970", StringComparison.OrdinalIgnoreCase),
      "Expected an expired identity-session Set-Cookie on the browser response.");

    HasSessionCookie(jarCookieContainer).ShouldBeFalse("The browser jar must no longer carry the identity-session cookie.");
    (await IsAuthenticatedAsync(browserHttpClient)).ShouldBeFalse();
  }

  public static async Task Protected_Page_Redirects_To_Login_After_Sign_Out()
  {
    (_, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    CookieContainer jarCookieContainer = CreateJar(sessionCookie);
    using HttpClient browserHttpClient = CreateBrowser(jarCookieContainer);

    HttpResponseMessage signOutHttpResponseMessage = await PostSignOutFormAsync(browserHttpClient);
    signOutHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.SeeOther);

    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "/Settings");
    httpRequestMessage.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));
    HttpResponseMessage pageHttpResponseMessage = await browserHttpClient.SendAsync(httpRequestMessage);

    pageHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
    pageHttpResponseMessage.Headers.Location.ShouldNotBeNull();
    pageHttpResponseMessage.Headers.Location!.OriginalString.ShouldStartWith(IdentitySessionCookieChallenge.LoginPath);
  }

  public static async Task BadRequest_And_Still_Signed_In_Given_Missing_Antiforgery_Token()
  {
    (_, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    CookieContainer jarCookieContainer = CreateJar(sessionCookie);
    using HttpClient browserHttpClient = CreateBrowser(jarCookieContainer);

    HttpResponseMessage httpResponseMessage = await browserHttpClient.PostAsync(
      SignOutBrowserSession.Path,
      new FormUrlEncodedContent([]));

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    httpResponseMessage.Headers.Location.ShouldBeNull();
    HasSessionCookie(jarCookieContainer).ShouldBeTrue();
    (await IsAuthenticatedAsync(browserHttpClient)).ShouldBeTrue("A rejected sign-out must not end the session.");
  }

  public static async Task BadRequest_Given_Token_Without_Its_Antiforgery_Cookie()
  {
    (_, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

    CookieContainer mintingJarCookieContainer = CreateJar(sessionCookie);
    using HttpClient mintingBrowserHttpClient = CreateBrowser(mintingJarCookieContainer);
    SignOutBrowserSession.AntiforgeryToken antiforgeryToken = await GetAntiforgeryTokenAsync(mintingBrowserHttpClient);

    CookieContainer replayJarCookieContainer = CreateJar(sessionCookie);
    using HttpClient replayBrowserHttpClient = CreateBrowser(replayJarCookieContainer);
    HttpResponseMessage httpResponseMessage = await replayBrowserHttpClient.PostAsync(
      SignOutBrowserSession.Path,
      new FormUrlEncodedContent([new(antiforgeryToken.FormFieldName, antiforgeryToken.RequestToken)]));

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    (await IsAuthenticatedAsync(replayBrowserHttpClient)).ShouldBeTrue();
  }

  public static async Task Idempotent_Given_Anonymous_Browser()
  {
    CookieContainer jarCookieContainer = new();
    using HttpClient browserHttpClient = CreateBrowser(jarCookieContainer);

    HttpResponseMessage httpResponseMessage = await PostSignOutFormAsync(browserHttpClient);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.SeeOther);
    httpResponseMessage.Headers.Location!.OriginalString.ShouldBe(SignOutBrowserSession.RedirectPath);
  }

  public static async Task Server_Mode_Loopback_Leaves_Browser_Signed_In_Browser_Post_Clears_It()
  {
    (_, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    CookieContainer jarCookieContainer = CreateJar(sessionCookie);
    using HttpClient browserHttpClient = CreateBrowser(jarCookieContainer);

    DefaultHttpContext circuitDefaultHttpContext = new();
    circuitDefaultHttpContext.Request.Headers.Cookie = jarCookieContainer.GetCookieHeader(BaseUri);
    circuitDefaultHttpContext.Request.Host = new HostString(BaseUri.Authority);
    using HttpClient loopbackHttpClient = new(
      new IdentitySessionCookieForwardingHandler(new HttpContextAccessor { HttpContext = circuitDefaultHttpContext })
      {
        InnerHandler = new HttpClientHandler { UseCookies = false, CheckCertificateRevocationList = true }
      })
    { BaseAddress = BaseUri };

    HttpResponseMessage loopbackHttpResponseMessage = await loopbackHttpClient.PostAsync(EndBrowserSession.Command.RouteTemplate, content: null);
    loopbackHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    loopbackHttpResponseMessage.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? loopbackSetCookies).ShouldBeTrue();
    loopbackSetCookies!.ShouldContain(
      value => value.StartsWith(IdentitySessionDefaults.CookieName + "=", StringComparison.Ordinal),
      "The deletion exists — but only on the loopback HttpClient response.");

    HasSessionCookie(jarCookieContainer).ShouldBeTrue("The loopback deletion never reaches the browser jar (the task 251 bug).");
    (await IsAuthenticatedAsync(browserHttpClient)).ShouldBeTrue("Browser is still signed in after the loopback sign-out.");

    HttpResponseMessage browserHttpResponseMessage = await PostSignOutFormAsync(browserHttpClient);

    browserHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.SeeOther);
    HasSessionCookie(jarCookieContainer).ShouldBeFalse("The browser form POST clears the browser-visible cookie.");
    (await IsAuthenticatedAsync(browserHttpClient)).ShouldBeFalse();
  }

  private static async Task<HttpResponseMessage> PostSignOutFormAsync(HttpClient browserHttpClient)
  {
    SignOutBrowserSession.AntiforgeryToken antiforgeryToken = await GetAntiforgeryTokenAsync(browserHttpClient);
    return await browserHttpClient.PostAsync(
      SignOutBrowserSession.Path,
      new FormUrlEncodedContent([new(antiforgeryToken.FormFieldName, antiforgeryToken.RequestToken)]));
  }

  private static async Task<SignOutBrowserSession.AntiforgeryToken> GetAntiforgeryTokenAsync(HttpClient browserHttpClient)
  {
    HttpResponseMessage httpResponseMessage = await browserHttpClient.GetAsync(SignOutBrowserSession.AntiforgeryTokenPath);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    SignOutBrowserSession.AntiforgeryToken? antiforgeryToken =
      JsonSerializer.Deserialize<SignOutBrowserSession.AntiforgeryToken>(json, ContractSerializationDefaults.JsonSerializerOptions);
    antiforgeryToken.ShouldNotBeNull();
    antiforgeryToken.FormFieldName.ShouldNotBeNullOrWhiteSpace();
    antiforgeryToken.RequestToken.ShouldNotBeNullOrWhiteSpace();
    return antiforgeryToken;
  }

  private static async Task<bool> IsAuthenticatedAsync(HttpClient browserHttpClient)
  {
    HttpResponseMessage httpResponseMessage = await browserHttpClient.GetAsync(GetCurrentSession.Query.RouteTemplate);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    GetCurrentSession.Response sessionResponse =
      JsonSerializer.Deserialize<GetCurrentSession.Response>(json, ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetCurrentSession response deserialized to null.");
    return sessionResponse.IsAuthenticated;
  }

  private static CookieContainer CreateJar(string sessionCookie)
  {
    string[] nameValue = sessionCookie.Split('=', 2);
    nameValue.Length.ShouldBe(2);
    CookieContainer jarCookieContainer = new();
    jarCookieContainer.Add(BaseUri, new Cookie(nameValue[0].Trim(), nameValue[1].Trim()));
    return jarCookieContainer;
  }

  private static bool HasSessionCookie(CookieContainer jarCookieContainer) =>
    jarCookieContainer.GetCookies(BaseUri).Any(cookie => cookie.Name == IdentitySessionDefaults.CookieName && !cookie.Expired);

  private static HttpClient CreateBrowser(CookieContainer jarCookieContainer)
  {
    HttpClientHandler httpClientHandler = new()
    {
      AllowAutoRedirect = false,
      UseCookies = true,
      CookieContainer = jarCookieContainer,
      CheckCertificateRevocationList = true,
    };
    return new HttpClient(httpClientHandler) { BaseAddress = BaseUri };
  }
}
