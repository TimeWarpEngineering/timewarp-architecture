#region Purpose
// RFC 9421 sign and verify for Web Bot Auth, without booting the web-server host.
#endregion

#region Design
// The class sees internal web-server types (InternalsVisibleTo). It does not call SetupOnce, so
// it does not start Aspire. The Ed25519 vector is RFC 8032 test 1, which is also the RFC 8037
// appendix A.3 JWK. The thumbprint is the RFC 7638 value published for that x. The PEM is the
// PKCS#8 encoding of that same seed (BEGIN PRIVATE KEY). It is a published test vector, not a
// deployment key. The signature base is the RFC 9421 section 2.5 shape: covered lines end with
// LF and the @signature-params line does not. Verification uses the published public key bytes,
// not the private key object. The directory signs the authority the verifier requested and never
// SiteMetadata:BaseUrl (Render takes no SiteMetadata). Outside Development and Testing the handler
// does not take Signature-Agent from the inbound Host.
// This file is not a Jaribu runfile. CI runs it with the integration project.
#endregion

namespace WebBotAuthSigning_;

internal class RoundTrip_
{
  private const string PublicX = "11qYAYKxCrfVS_7TyWQHOg7hcvPapiMlrwIaaPcHURo";
  private const string Thumbprint = "kPrK_qmxVWaYVA9wwBF6Iuo3vVzz7TxHCTwXBygrS4k";
  private const string EmptyMessageSignatureHex =
    "e5564300c360ac729086e2cc806e828a84877f1eb8e5d974d873e065224901555fb8821590a33bacc61e39701cf9b46bd25bf5f0595bbe24655141438e7a100b";
  private const string PrivateJwk =
    """
    {"kty":"OKP","crv":"Ed25519","d":"nWGxne_9WmC6hEr0kuwsxERJxWl7MmkZcDusAxyuf2A","x":"11qYAYKxCrfVS_7TyWQHOg7hcvPapiMlrwIaaPcHURo"}
    """;
  private const string PrivatePem =
    """
    -----BEGIN PRIVATE KEY-----
    MC4CAQAwBQYDK2VwBCIEIJ1hsZ3v/VpguoRK9JLsLMREScVpezJpGXA7rAMcrn9g
    -----END PRIVATE KEY-----
    """;
  private const long Created = 1735689600;

  private const string RequestBase =
    """
    "@authority": target.example
    "signature-agent": "https://inbound.example"
    "@signature-params": ("@authority" "signature-agent");created=1735689600;expires=1735689660;keyid="kPrK_qmxVWaYVA9wwBF6Iuo3vVzz7TxHCTwXBygrS4k";alg="ed25519";tag="web-bot-auth"
    """;

  private const string DirectoryBase =
    """
    "@authority";req: example.com
    "@signature-params": ("@authority";req);created=1735689600;expires=1735689660;keyid="kPrK_qmxVWaYVA9wwBF6Iuo3vVzz7TxHCTwXBygrS4k";alg="ed25519";tag="http-message-signatures-directory"
    """;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<RoundTrip_>();

  public static async Task Rfc8032_Empty_Message_Should_Match_The_Test_Vector()
  {
    await Task.CompletedTask;
    WebBotAuthKey webBotAuthKey = WebBotAuthKey.FromJwk(PrivateJwk);
    byte[] signature = webBotAuthKey.Sign([]);
    Convert.ToHexString(signature).ToLowerInvariant().ShouldBe(EmptyMessageSignatureHex);
    WebBotAuthKey.Verify(webBotAuthKey.PublicKey, [], signature).ShouldBeTrue();
  }

  public static async Task Rfc7638_Thumbprint_Should_Match_The_Published_Vector()
  {
    await Task.CompletedTask;
    WebBotAuthKey.ThumbprintOf(PublicX).ShouldBe(Thumbprint);
    WebBotAuthKey webBotAuthKey = WebBotAuthKey.FromPem(PrivatePem);
    webBotAuthKey.PublicKeyBase64Url.ShouldBe(PublicX);
    webBotAuthKey.KeyId.ShouldBe(Thumbprint);
    webBotAuthKey.Thumbprint.ShouldBe(Thumbprint);
  }

  public static async Task Request_Signature_Base_Should_Verify_With_The_Published_Jwk()
  {
    await Task.CompletedTask;
    WebBotAuthKey webBotAuthKey = WebBotAuthKey.FromJwk(PrivateJwk);
    WebBotAuthSignature.RequestComponents requestComponents = WebBotAuthSignature.SignRequest(
      webBotAuthKey,
      new Uri("https://target.example/hook"),
      "https://inbound.example",
      Created);
    requestComponents.SignatureBase.ShouldBe(Normalized(RequestBase));
    requestComponents.SignatureAgent.ShouldBe("\"https://inbound.example\"");
    requestComponents.SignatureInput.ShouldBe("sig1=" + ParametersOf(requestComponents.SignatureBase));
    byte[] signature = DecodeSignature(requestComponents.Signature);
    WebBotAuthKey.Verify(Base64Url.DecodeFromChars(PublicX), Encoding.UTF8.GetBytes(requestComponents.SignatureBase), signature).ShouldBeTrue();
  }

  public static async Task Directory_Signature_Base_Should_Verify_With_The_Published_Jwk()
  {
    await Task.CompletedTask;
    WebBotAuthKey webBotAuthKey = WebBotAuthKey.FromPem(PrivatePem);
    WebBotAuthSignature.DirectoryComponents directoryComponents = WebBotAuthSignature.SignDirectory(webBotAuthKey, "example.com", Created);
    directoryComponents.SignatureBase.ShouldBe(Normalized(DirectoryBase));
    byte[] signature = DecodeSignature(directoryComponents.Signature);
    WebBotAuthKey.Verify(webBotAuthKey.PublicKey, Encoding.UTF8.GetBytes(directoryComponents.SignatureBase), signature).ShouldBeTrue();
  }

  public static async Task Public_Jwk_Serialization_Should_Omit_D_Even_When_The_Source_Has_It()
  {
    await Task.CompletedTask;
    WebBotAuthKey webBotAuthKey = WebBotAuthKey.FromJwk(PrivateJwk);
    string json = JsonSerializer.Serialize(new WebBotAuthDirectoryBody([webBotAuthKey.ToPublicJwk()]));
    json.ShouldNotContain("\"d\"");
    json.ShouldNotContain("nWGxne_9WmC6hEr0kuwsxERJxWl7MmkZcDusAxyuf2A");
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    JsonElement published = jsonDocument.RootElement.GetProperty("keys")[0];
    published.TryGetProperty("d", out _).ShouldBeFalse();
    published.GetProperty("x").GetString().ShouldBe(PublicX);
    published.GetProperty("kty").GetString().ShouldBe("OKP");
    published.GetProperty("crv").GetString().ShouldBe("Ed25519");
    published.GetProperty("kid").GetString().ShouldBe(Thumbprint);
    published.GetProperty("use").GetString().ShouldBe("sig");
    published.GetProperty("alg").GetString().ShouldBe("EdDSA");
  }

  public static async Task Handler_Should_Set_The_Three_Headers_And_A_Verifiable_Signature()
  {
    await Task.CompletedTask;
    WebBotAuthSigningHandler webBotAuthSigningHandler = Handler(Options(PrivateJwk), environment: Environments.Production, agentOrigin: "https://inbound.example");
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, "https://target.example/hook");
    webBotAuthSigningHandler.Apply(httpRequestMessage);

    string signatureAgent = httpRequestMessage.Headers.GetValues("Signature-Agent").Single();
    string signatureInput = httpRequestMessage.Headers.GetValues("Signature-Input").Single();
    string signatureHeader = httpRequestMessage.Headers.GetValues("Signature").Single();
    signatureAgent.ShouldBe("\"https://inbound.example\"");
    signatureInput.ShouldContain("(\"@authority\" \"signature-agent\")");
    signatureInput.ShouldContain("created=1735689600");
    signatureInput.ShouldContain("expires=1735689660");
    signatureInput.ShouldContain("keyid=\"" + Thumbprint + "\"");
    signatureInput.ShouldContain("alg=\"ed25519\"");
    signatureInput.ShouldContain("tag=\"web-bot-auth\"");
    string parameters = signatureInput["sig1=".Length..];
    string signatureBase = "\"@authority\": target.example\n\"signature-agent\": " + signatureAgent + "\n\"@signature-params\": " + parameters;
    WebBotAuthKey.Verify(
      Base64Url.DecodeFromChars(PublicX),
      Encoding.UTF8.GetBytes(signatureBase),
      DecodeSignature(signatureHeader)).ShouldBeTrue();
  }

  public static async Task Handler_Should_Not_Send_When_The_Key_Is_Missing()
  {
    RecordingHandler recordingHandler = new();
    WebBotAuthSigningHandler webBotAuthSigningHandler = Handler(new WebBotAuthOptions(), Environments.Production, agentOrigin: "https://inbound.example");
    webBotAuthSigningHandler.InnerHandler = recordingHandler;
    using HttpMessageInvoker httpMessageInvoker = new(webBotAuthSigningHandler);
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "https://target.example/hook");

    await Should.ThrowAsync<InvalidOperationException>(async () => await httpMessageInvoker.SendAsync(httpRequestMessage, CancellationToken.None));
    recordingHandler.Calls.ShouldBe(0);
  }

  public static async Task Production_Without_A_Key_Should_Have_No_Current_Key()
  {
    await Task.CompletedTask;
    WebBotAuthKeySource webBotAuthKeySource = Source(new WebBotAuthOptions(), Environments.Production);
    webBotAuthKeySource.CurrentWebBotAuthKey.ShouldBeNull();
  }

  public static async Task Development_Without_A_Key_Should_Mint_One_Ephemeral_Key()
  {
    await Task.CompletedTask;
    WebBotAuthKeySource webBotAuthKeySource = Source(new WebBotAuthOptions(), Environments.Development);
    WebBotAuthKey firstWebBotAuthKey = webBotAuthKeySource.CurrentWebBotAuthKey!;
    WebBotAuthKey secondWebBotAuthKey = webBotAuthKeySource.CurrentWebBotAuthKey!;
    firstWebBotAuthKey.IsEphemeral.ShouldBeTrue();
    ReferenceEquals(firstWebBotAuthKey, secondWebBotAuthKey).ShouldBeTrue();
    firstWebBotAuthKey.PublicKey.Length.ShouldBe(32);
    JsonSerializer.Serialize(firstWebBotAuthKey.ToPublicJwk()).ShouldNotContain("\"d\"");
  }

  public static async Task AllowEphemeralKey_Should_Mint_Outside_Development()
  {
    await Task.CompletedTask;
    WebBotAuthOptions webBotAuthOptions = new() { AllowEphemeralKey = true };
    WebBotAuthKeySource webBotAuthKeySource = Source(webBotAuthOptions, Environments.Production);
    webBotAuthKeySource.CurrentWebBotAuthKey!.IsEphemeral.ShouldBeTrue();
  }

  public static async Task Configured_Jwk_In_Production_Should_Use_That_Key()
  {
    await Task.CompletedTask;
    WebBotAuthOptions webBotAuthOptions = new() { PrivateKeyJwk = PrivateJwk };
    WebBotAuthKey webBotAuthKey = Source(webBotAuthOptions, Environments.Production).CurrentWebBotAuthKey!;
    webBotAuthKey.IsEphemeral.ShouldBeFalse();
    webBotAuthKey.PublicKeyBase64Url.ShouldBe(PublicX);
  }

  public static async Task Validator_Should_Reject_Two_Sources_And_A_Bad_Pem_Without_Echoing_It()
  {
    await Task.CompletedTask;
    WebBotAuthOptionsValidator webBotAuthOptionsValidator = new();
    const string junk = "-----BEGIN PRIVATE KEY-----\nNOT-A-KEY\n-----END PRIVATE KEY-----";
    ValidationResult bothValidationResult = webBotAuthOptionsValidator.Validate(new WebBotAuthOptions { PrivateKeyPem = PrivatePem, PrivateKeyJwk = PrivateJwk });
    bothValidationResult.IsValid.ShouldBeFalse();
    ValidationResult badValidationResult = webBotAuthOptionsValidator.Validate(new WebBotAuthOptions { PrivateKeyPem = junk });
    badValidationResult.IsValid.ShouldBeFalse();
    string messages = string.Join(" ", badValidationResult.Errors.Select(static validationFailure => validationFailure.ErrorMessage));
    messages.ShouldNotContain("NOT-A-KEY");
    messages.ShouldNotContain("BEGIN PRIVATE KEY");
    webBotAuthOptionsValidator.Validate(new WebBotAuthOptions { PrivateKeyPem = "   " }).IsValid.ShouldBeFalse();
    webBotAuthOptionsValidator.Validate(new WebBotAuthOptions()).IsValid.ShouldBeTrue();
  }

  public static async Task Directory_Render_Should_Be_400_Without_A_Host_And_503_Without_A_Key()
  {
    DefaultHttpContext noHostDefaultHttpContext = new() { Response = { Body = new MemoryStream() } };
    Microsoft.AspNetCore.Http.HttpResults.ContentHttpResult missingHostContentHttpResult = WebBotAuthDirectory.Render(
      noHostDefaultHttpContext,
      Key(),
      global::System.TimeProvider.System).ShouldBeOfType<Microsoft.AspNetCore.Http.HttpResults.ContentHttpResult>();
    missingHostContentHttpResult.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);

    DefaultHttpContext noKeyDefaultHttpContext = Context("https", "example.com");
    Microsoft.AspNetCore.Http.HttpResults.ContentHttpResult missingKeyContentHttpResult = WebBotAuthDirectory.Render(
      noKeyDefaultHttpContext,
      webBotAuthKey: null,
      global::System.TimeProvider.System).ShouldBeOfType<Microsoft.AspNetCore.Http.HttpResults.ContentHttpResult>();
    missingKeyContentHttpResult.StatusCode.ShouldBe(StatusCodes.Status503ServiceUnavailable);
    missingKeyContentHttpResult.StatusCode.ShouldNotBe(402);
    noKeyDefaultHttpContext.Response.Headers.CacheControl.ToString().ShouldBe("no-store");
    await Task.CompletedTask;
  }

  public static async Task Directory_Render_Should_Return_A_Signed_Public_Jwks()
  {
    WebBotAuthKey webBotAuthKey = WebBotAuthKey.FromJwk(PrivateJwk);
    DefaultHttpContext defaultHttpContext = Context("https", "example.com");
    Microsoft.AspNetCore.Http.HttpResults.ContentHttpResult contentHttpResult = WebBotAuthDirectory.Render(
      defaultHttpContext,
      webBotAuthKey,
      new FrozenTime()).ShouldBeOfType<Microsoft.AspNetCore.Http.HttpResults.ContentHttpResult>();

    contentHttpResult.StatusCode.ShouldBe(StatusCodes.Status200OK);
    contentHttpResult.ContentType.ShouldStartWith("application/http-message-signatures-directory+json");
    string json = contentHttpResult.ResponseContent!;
    json.ShouldNotContain("\"d\":");
    string signatureInput = defaultHttpContext.Response.Headers["Signature-Input"].ToString();
    string signatureHeader = defaultHttpContext.Response.Headers["Signature"].ToString();
    string parameters = signatureInput["sig1=".Length..];
    string signatureBase = "\"@authority\";req: example.com\n\"@signature-params\": " + parameters;
    signatureBase.ShouldBe(Normalized(DirectoryBase));
    WebBotAuthKey.Verify(webBotAuthKey.PublicKey, Encoding.UTF8.GetBytes(signatureBase), DecodeSignature(signatureHeader)).ShouldBeTrue();
    defaultHttpContext.Response.Headers.CacheControl.ToString().ShouldBe("public, max-age=60");
    await Task.CompletedTask;
  }

  public static async Task Directory_Render_Should_Sign_The_Public_Authority_The_Verifier_Requested()
  {
    WebBotAuthKey webBotAuthKey = WebBotAuthKey.FromJwk(PrivateJwk);
    DefaultHttpContext defaultHttpContext = Context("http", "web-server:8080");
    defaultHttpContext.Request.Headers["X-Forwarded-Proto"] = "https";
    defaultHttpContext.Request.Headers["X-Forwarded-Host"] = "agent.example";
    WebBotAuthDirectory.Render(defaultHttpContext, webBotAuthKey, new FrozenTime())
      .ShouldBeOfType<Microsoft.AspNetCore.Http.HttpResults.ContentHttpResult>()
      .StatusCode.ShouldBe(StatusCodes.Status200OK);

    string parameters = defaultHttpContext.Response.Headers["Signature-Input"].ToString()["sig1=".Length..];
    string signatureBase = "\"@authority\";req: agent.example\n\"@signature-params\": " + parameters;
    byte[] signature = DecodeSignature(defaultHttpContext.Response.Headers["Signature"].ToString());
    WebBotAuthKey.Verify(webBotAuthKey.PublicKey, Encoding.UTF8.GetBytes(signatureBase), signature).ShouldBeTrue();
    string wrongBase = "\"@authority\";req: web-server:8080\n\"@signature-params\": " + parameters;
    WebBotAuthKey.Verify(webBotAuthKey.PublicKey, Encoding.UTF8.GetBytes(wrongBase), signature).ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Handler_In_Production_Should_Not_Take_Signature_Agent_From_The_Inbound_Host()
  {
    RecordingHandler recordingHandler = new();
    WebBotAuthSigningHandler webBotAuthSigningHandler = Handler(
      new WebBotAuthOptions { PrivateKeyJwk = PrivateJwk },
      Environments.Production,
      new SiteMetadata(),
      InboundAccessor("forged.example"));
    webBotAuthSigningHandler.InnerHandler = recordingHandler;
    using HttpMessageInvoker httpMessageInvoker = new(webBotAuthSigningHandler);
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "https://target.example/hook");

    await Should.ThrowAsync<InvalidOperationException>(async () => await httpMessageInvoker.SendAsync(httpRequestMessage, CancellationToken.None));
    recordingHandler.Calls.ShouldBe(0);
  }

  public static async Task Handler_In_Production_Should_Use_The_Site_Base_Url_When_AgentOrigin_Is_Unset()
  {
    await Task.CompletedTask;
    WebBotAuthSigningHandler webBotAuthSigningHandler = Handler(
      new WebBotAuthOptions { PrivateKeyJwk = PrivateJwk },
      Environments.Production,
      new SiteMetadata { BaseUrlUri = new Uri("https://app.example/prefix/") },
      InboundAccessor("forged.example"));
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "https://target.example/hook");
    webBotAuthSigningHandler.Apply(httpRequestMessage);
    httpRequestMessage.Headers.GetValues("Signature-Agent").Single().ShouldBe("\"https://app.example\"");
  }

  public static async Task Handler_In_Development_May_Use_The_Inbound_Origin()
  {
    await Task.CompletedTask;
    WebBotAuthSigningHandler webBotAuthSigningHandler = Handler(
      new WebBotAuthOptions { PrivateKeyJwk = PrivateJwk },
      Environments.Development,
      new SiteMetadata(),
      InboundAccessor("dev.example"));
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "https://target.example/hook");
    webBotAuthSigningHandler.Apply(httpRequestMessage);
    httpRequestMessage.Headers.GetValues("Signature-Agent").Single().ShouldBe("\"https://dev.example\"");
  }

  private static string Normalized(string raw) => raw.Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd('\n');

  private static string ParametersOf(string signatureBase)
  {
    const string marker = "\"@signature-params\": ";
    int start = signatureBase.IndexOf(marker, StringComparison.Ordinal);
    return signatureBase[(start + marker.Length)..];
  }

  private static byte[] DecodeSignature(string signatureHeader)
  {
    signatureHeader.ShouldStartWith("sig1=:");
    signatureHeader.ShouldEndWith(":");
    return Convert.FromBase64String(signatureHeader["sig1=:".Length..^1]);
  }

  private static WebBotAuthKey Key() => WebBotAuthKey.FromJwk(PrivateJwk);

  private static WebBotAuthOptions Options(string jwk) => new() { PrivateKeyJwk = jwk, AgentOriginUri = new Uri("https://inbound.example") };

  private static WebBotAuthSigningHandler Handler(WebBotAuthOptions webBotAuthOptions, string environment, string agentOrigin)
  {
    webBotAuthOptions.AgentOriginUri = new Uri(agentOrigin);
    return Handler(webBotAuthOptions, environment, new SiteMetadata(), new HttpContextAccessor());
  }

  private static WebBotAuthSigningHandler Handler(
    WebBotAuthOptions webBotAuthOptions,
    string environment,
    SiteMetadata siteMetadata,
    IHttpContextAccessor httpContextAccessor) =>
    new(
      Source(webBotAuthOptions, environment),
      Microsoft.Extensions.Options.Options.Create(webBotAuthOptions),
      Microsoft.Extensions.Options.Options.Create(siteMetadata),
      httpContextAccessor,
      new FakeHostEnvironment(environment),
      new FrozenTime());

  private static HttpContextAccessor InboundAccessor(string forwardedHost)
  {
    DefaultHttpContext defaultHttpContext = Context("http", "web-server:8080");
    defaultHttpContext.Request.Headers["X-Forwarded-Proto"] = "https";
    defaultHttpContext.Request.Headers["X-Forwarded-Host"] = forwardedHost;
    return new HttpContextAccessor { HttpContext = defaultHttpContext };
  }

  private static WebBotAuthKeySource Source(WebBotAuthOptions webBotAuthOptions, string environment) =>
    new(Microsoft.Extensions.Options.Options.Create(webBotAuthOptions), new FakeHostEnvironment(environment), NullLogger<WebBotAuthKeySource>.Instance);

  private static DefaultHttpContext Context(string scheme, string host)
  {
    DefaultHttpContext defaultHttpContext = new() { Response = { Body = new MemoryStream() } };
    defaultHttpContext.Request.Scheme = scheme;
    defaultHttpContext.Request.Host = new HostString(host);
    return defaultHttpContext;
  }

  private sealed class FrozenTime : global::System.TimeProvider
  {
    public override DateTimeOffset GetUtcNow() => DateTimeOffset.FromUnixTimeSeconds(Created);
  }

  private sealed class FakeHostEnvironment : IHostEnvironment
  {
    public FakeHostEnvironment(string environmentName) => EnvironmentName = environmentName;

    public string EnvironmentName { get; set; }
    public string ApplicationName { get; set; } = "web-bot-auth-tests";
    public string ContentRootPath { get; set; } = ".";
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
  }

  private sealed class RecordingHandler : HttpMessageHandler
  {
    public int Calls { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
      Calls++;
      return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
    }
  }
}
