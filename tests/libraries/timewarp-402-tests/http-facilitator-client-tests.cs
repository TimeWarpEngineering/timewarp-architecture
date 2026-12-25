#region Purpose
// HttpFacilitatorClient verify/settle/supported against a stub HttpMessageHandler (no live network).
#endregion

#region Design
// Proves the HTTP client maps facilitator JSON correctly and never requires a real facilitator URL
// to respond — CI-safe companion to the pure MockFacilitator used by PaymentGate tests.
#endregion

namespace HttpFacilitatorClient_;

internal class VerifySettleSupported
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<VerifySettleSupported>();

  public static async Task Verify_deserializes_isValid_body()
  {
    RecordingHandler recordingHandler = new((httpRequestMessage, _) =>
    {
      httpRequestMessage.Method.ShouldBe(HttpMethod.Post);
      httpRequestMessage.RequestUri!.AbsolutePath.ShouldEndWith("/verify");
      return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { isValid = true }));
    });

    using HttpFacilitatorClient httpFacilitatorClient = CreateClient(recordingHandler);
    FacilitatorVerifyResult facilitatorVerifyResult = await httpFacilitatorClient.VerifyAsync(SampleRequest());

    facilitatorVerifyResult.IsValid.ShouldBeTrue();
    facilitatorVerifyResult.InvalidReason.ShouldBeNull();
  }

  public static async Task Verify_maps_http_error_when_body_empty()
  {
    RecordingHandler recordingHandler = new((_, _) =>
      Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadGateway)));

    using HttpFacilitatorClient httpFacilitatorClient = CreateClient(recordingHandler);
    FacilitatorVerifyResult facilitatorVerifyResult = await httpFacilitatorClient.VerifyAsync(SampleRequest());

    facilitatorVerifyResult.IsValid.ShouldBeFalse();
    facilitatorVerifyResult.InvalidReason.ShouldBe("facilitator_http_502");
  }

  public static async Task Mpp_distinguishes_unreadable_verify_and_settle_replies()
  {
    foreach (string stage in new[] { "verify", "settle", "empty" })
    {
      RecordingHandler recordingHandler = new((httpRequestMessage, _) =>
      {
        if (stage != "verify" && httpRequestMessage.RequestUri!.AbsolutePath.EndsWith("/verify", StringComparison.Ordinal))
        {
          return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { isValid = true }));
        }

        return Task.FromResult(stage == "empty"
          ? new HttpResponseMessage(HttpStatusCode.OK)
          : new HttpResponseMessage(HttpStatusCode.BadGateway) { Content = new StringContent("<html>Bad Gateway</html>") });
      });
      using HttpFacilitatorClient httpFacilitatorClient = CreateClient(recordingHandler);
      MppFixture mppFixture = new(httpFacilitatorClient);
      PaymentOptions paymentOptions = MppFixture.Options();
      string credential = MppFixture.Credential(mppFixture.Challenge(paymentOptions));
      MppRailOutcome mppRailOutcome = await mppFixture.MppRail.VerifyAsync(paymentOptions, credential);
      mppRailOutcome.ShouldBeOfType<MppRailRejected>().Reason.ShouldBe(stage == "verify" ? "facilitator_verify_failed" : "settlement_uncertain");
    }
  }

  public static async Task Settle_deserializes_success_body()
  {
    RecordingHandler recordingHandler = new((httpRequestMessage, _) =>
    {
      httpRequestMessage.Method.ShouldBe(HttpMethod.Post);
      httpRequestMessage.RequestUri!.AbsolutePath.ShouldEndWith("/settle");
      return Task.FromResult(JsonResponse(HttpStatusCode.OK, new
      {
        success = true,
        transaction = "0xhttp-settle",
        network = "eip155:84532",
        payer = "0x000000000000000000000000000000000000dEaD",
      }));
    });

    using HttpFacilitatorClient httpFacilitatorClient = CreateClient(recordingHandler);
    FacilitatorSettleResult facilitatorSettleResult = await httpFacilitatorClient.SettleAsync(SampleRequest());

    facilitatorSettleResult.Success.ShouldBeTrue();
    facilitatorSettleResult.Transaction.ShouldBe("0xhttp-settle");
    facilitatorSettleResult.Network.ShouldBe("eip155:84532");
  }

  public static async Task Supported_returns_kinds()
  {
    RecordingHandler recordingHandler = new((httpRequestMessage, _) =>
    {
      httpRequestMessage.Method.ShouldBe(HttpMethod.Get);
      httpRequestMessage.RequestUri!.AbsolutePath.ShouldEndWith("/supported");
      return Task.FromResult(JsonResponse(HttpStatusCode.OK, new
      {
        kinds = new[]
        {
          new { x402Version = 2, scheme = "exact", network = "eip155:84532" },
        },
      }));
    });

    using HttpFacilitatorClient httpFacilitatorClient = CreateClient(recordingHandler);
    FacilitatorSupported facilitatorSupported = await httpFacilitatorClient.GetSupportedAsync();

    facilitatorSupported.Kinds.Count.ShouldBe(1);
    facilitatorSupported.Kinds[0].Scheme.ShouldBe("exact");
    facilitatorSupported.Kinds[0].Network.ShouldBe("eip155:84532");
  }

  public static async Task Auth_header_factory_is_applied()
  {
    string? seenAuth = null;
    RecordingHandler recordingHandler = new((httpRequestMessage, _) =>
    {
      if (httpRequestMessage.Headers.TryGetValues("Authorization", out IEnumerable<string>? values))
      {
        seenAuth = values.Single();
      }

      return Task.FromResult(JsonResponse(HttpStatusCode.OK, new { isValid = true }));
    });

    using HttpClient httpClient = new(recordingHandler) { BaseAddress = new Uri("https://facilitator.test/") };
    using HttpFacilitatorClient httpFacilitatorClient = new(
      "https://facilitator.test",
      httpClient,
      createAuthHeaders: (_, _) => Task.FromResult<IReadOnlyDictionary<string, string>>(
        new Dictionary<string, string> { ["Authorization"] = "Bearer test-token" }));

    await httpFacilitatorClient.VerifyAsync(SampleRequest());
    seenAuth.ShouldBe("Bearer test-token");
  }

  private static HttpFacilitatorClient CreateClient(HttpMessageHandler httpMessageHandler)
  {
    HttpClient httpClient = new(httpMessageHandler) { BaseAddress = new Uri("https://facilitator.test/") };
    return new HttpFacilitatorClient("https://facilitator.test", httpClient);
  }

  private static FacilitatorPaymentRequest SampleRequest()
  {
    using JsonDocument payloadJsonDocument = JsonDocument.Parse("""{"x402Version":2}""");
    using JsonDocument requirementsJsonDocument = JsonDocument.Parse("""{"scheme":"exact"}""");
    return new FacilitatorPaymentRequest
    {
      X402Version = 2,
      PaymentPayload = payloadJsonDocument.RootElement.Clone(),
      PaymentRequirements = requirementsJsonDocument.RootElement.Clone(),
    };
  }

  private static HttpResponseMessage JsonResponse(HttpStatusCode httpStatusCode, object body) =>
    new(httpStatusCode)
    {
      Content = JsonContent.Create(body),
    };

  private sealed class RecordingHandler : HttpMessageHandler
  {
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Responder;

    public RecordingHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
    {
      Responder = responder;
    }

    protected override Task<HttpResponseMessage> SendAsync(
      HttpRequestMessage request,
      CancellationToken cancellationToken) =>
      Responder(request, cancellationToken);
  }
}
