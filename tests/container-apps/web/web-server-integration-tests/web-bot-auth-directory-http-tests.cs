#region Purpose
// Hosted check that the Web Bot Auth directory publishes a public Ed25519 JWKS and a verifiable signature.
#endregion

#region Design
// Split from the agent-readiness class so that file stays within the line limit. This host is
// Development, so the ephemeral key makes the directory 200. The signature is verified with the
// published x, and the body has no private d. The Development host never exercises the production
// 503 path. This file is not a Jaribu runfile. CI runs it with the integration project.
#endregion

namespace WebBotAuthDirectoryHttp_;

internal class SignedDirectory_
{
  private const string ProductionHost = "arch.timewarp.work";

  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  private static Uri BaseAddressUri => WebTestServerApplication.HttpClient.BaseAddress!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SignedDirectory_>();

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

  public static async Task Web_Bot_Auth_Directory_Should_Publish_A_Public_Ed25519_Jwks()
  {
    using HttpResponseMessage httpResponseMessage = await SendAsync("/.well-known/http-message-signatures-directory");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    ((int)httpResponseMessage.StatusCode).ShouldNotBe(402);
    httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("application/http-message-signatures-directory+json");
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    json.ShouldNotContain(ProductionHost);
    json.ShouldNotContain("\"d\":");
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    JsonElement published = jsonDocument.RootElement.GetProperty("keys")[0];
    published.TryGetProperty("d", out _).ShouldBeFalse();
    published.GetProperty("kty").GetString().ShouldBe("OKP");
    published.GetProperty("crv").GetString().ShouldBe("Ed25519");
    published.GetProperty("use").GetString().ShouldBe("sig");
    published.GetProperty("alg").GetString().ShouldBe("EdDSA");
    string x = published.GetProperty("x").GetString()!;
    byte[] publicKey = Base64Url.DecodeFromChars(x);
    publicKey.Length.ShouldBe(32);
    published.GetProperty("kid").GetString().ShouldNotBeNullOrWhiteSpace();

    string signatureInput = string.Join(", ", httpResponseMessage.Headers.GetValues("Signature-Input"));
    signatureInput.ShouldContain("\"@authority\";req");
    signatureInput.ShouldContain("alg=\"ed25519\"");
    signatureInput.ShouldContain("tag=\"http-message-signatures-directory\"");
    signatureInput.ShouldStartWith("sig1=");
    string parameters = signatureInput["sig1=".Length..];
    string authority = WebBotAuthSignature.AuthorityOf(BaseAddressUri);
    string signatureBase = "\"@authority\";req: " + authority + "\n\"@signature-params\": " + parameters;
    string signatureHeader = string.Join(", ", httpResponseMessage.Headers.GetValues("Signature"));
    signatureHeader.ShouldStartWith("sig1=:");
    signatureHeader.ShouldEndWith(":");
    byte[] signature = Convert.FromBase64String(signatureHeader["sig1=:".Length..^1]);
    WebBotAuthKey.Verify(publicKey, Encoding.UTF8.GetBytes(signatureBase), signature).ShouldBeTrue();
    httpResponseMessage.Headers.Contains("Signature-Agent").ShouldBeFalse();

    using HttpResponseMessage headHttpResponseMessage = await SendAsync(
      "/.well-known/http-message-signatures-directory",
      httpMethod: HttpMethod.Head);
    headHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    headHttpResponseMessage.Headers.Contains("Signature").ShouldBeTrue();
    (await headHttpResponseMessage.Content.ReadAsByteArrayAsync()).Length.ShouldBe(0);
  }

  private static async Task<HttpResponseMessage> SendAsync(string path, HttpMethod? httpMethod = null)
  {
    using HttpClient httpClient = new() { BaseAddress = BaseAddressUri };
    using HttpRequestMessage httpRequestMessage = new(httpMethod ?? HttpMethod.Get, path);
    HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);
    await httpResponseMessage.Content.LoadIntoBufferAsync();
    return httpResponseMessage;
  }
}
