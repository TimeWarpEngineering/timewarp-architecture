#region Purpose
// Lightning over x402 on PaymentGate with a fake NWC wallet: the bip122 accept beside eip155, settle through lookup_invoice, consume-once, and every refusal reason.
#endregion

#region Design
// ExactFixture wires PaymentGate to MockFacilitator, a LightningExactScheme over FakeExactWallet,
// an in-memory consume-once store, and a ManualTimeProvider. FakeExactWallet is an INwcClient that
// issues real BOLT11 strings (Bolt11TestEncoder) and answers lookup_invoice from its own invoices,
// pending until a test calls Pay, which is what the payer's Lightning payment does; an unknown hash
// throws NOT_FOUND as a wallet does. Each case changes one fact. The eip155 case proves a USDC
// signature still reaches the facilitator when Lightning is on.
#endregion

namespace LightningExact_;

internal sealed class FakeExactWallet : INwcClient
{
  public bool Down { get; set; }

  public long? AmountMsatsOverride { get; set; }

  public int MakeInvoiceCalls { get; private set; }

  public int LookupInvoiceCalls { get; private set; }

  public required TimeProvider TimeProvider { get; init; }

  public ConcurrentDictionary<string, (string Invoice, long AmountMsats, DateTimeOffset ExpiresAt)> Invoices { get; } = new(StringComparer.Ordinal);

  public ConcurrentDictionary<string, DateTimeOffset> Settled { get; } = new(StringComparer.Ordinal);

  public Task<NwcInvoice> MakeInvoiceAsync(NwcConnection nwcConnection, NwcMakeInvoiceRequest nwcMakeInvoiceRequest, CancellationToken cancellationToken = default)
  {
    MakeInvoiceCalls++;
    if (Down)
    {
      throw new NwcException(NwcException.RelayUnavailable, "relay down", fromWallet: false);
    }

    long amountMsats = AmountMsatsOverride ?? nwcMakeInvoiceRequest.AmountMsats;
    byte[] paymentHash = SHA256.HashData(RandomNumberGenerator.GetBytes(32));
    DateTimeOffset now = TimeProvider.GetUtcNow();
    string invoice = Bolt11TestEncoder.Encode("bc", amountMsats, paymentHash, now, nwcMakeInvoiceRequest.Expiry);
    string paymentHashHex = Convert.ToHexStringLower(paymentHash);
    Invoices[paymentHashHex] = (invoice, amountMsats, now + nwcMakeInvoiceRequest.Expiry);
    return Task.FromResult(new NwcInvoice(invoice, paymentHashHex, amountMsats, now + nwcMakeInvoiceRequest.Expiry));
  }

  public Task<NwcInvoiceLookup> LookupInvoiceAsync(NwcConnection nwcConnection, string paymentHash, CancellationToken cancellationToken = default)
  {
    LookupInvoiceCalls++;
    if (!Invoices.TryGetValue(paymentHash, out (string Invoice, long AmountMsats, DateTimeOffset ExpiresAt) entry))
    {
      throw new NwcException("NOT_FOUND", "invoice not found", fromWallet: true);
    }

    DateTimeOffset? settledAt = Settled.TryGetValue(paymentHash, out DateTimeOffset settled) ? settled : null;
    return Task.FromResult(new NwcInvoiceLookup(
      paymentHash,
      entry.Invoice,
      entry.AmountMsats,
      settledAt is null ? "pending" : "settled",
      settledAt,
      Preimage: null,
      entry.ExpiresAt));
  }

  public void Pay(string paymentHash) => Settled[paymentHash] = TimeProvider.GetUtcNow();
}

internal sealed class DenyingInvoicePermit : ILightningInvoicePermit
{
  public IDisposable? TryAcquire() => null;
}

internal sealed class ExactFixture
{
  public const string PayTo = "0x000000000000000000000000000000000000dEaD";

  public static readonly DateTimeOffset Start = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

  public ExactFixture(ILightningInvoicePermit? lightningInvoicePermit = null)
  {
    ManualTimeProvider = new ManualTimeProvider(Start);
    FakeExactWallet = new FakeExactWallet { TimeProvider = ManualTimeProvider };
    InMemoryPaymentReferenceStore = new InMemoryPaymentReferenceStore();
    MockFacilitator = new MockFacilitator();
    PaymentGate = new PaymentGate(
      MockFacilitator,
      mppRail: null,
      new LightningExactScheme(FakeExactWallet, InMemoryPaymentReferenceStore, lightningInvoicePermit, ManualTimeProvider));
  }

  public ManualTimeProvider ManualTimeProvider { get; }

  public FakeExactWallet FakeExactWallet { get; }

  public InMemoryPaymentReferenceStore InMemoryPaymentReferenceStore { get; }

  public MockFacilitator MockFacilitator { get; }

  public PaymentGate PaymentGate { get; }

  public static PaymentOptions Options() =>
    PaymentOptions.CreateTestnetDefaults(PayTo, "/api/tip") with
    {
      LightningExactOptions = new LightningExactOptions
      {
        NwcConnection = NwcConnection.Parse(FakeNwcRelay.ConnectionString("wss://relay.example.test")),
        AmountSats = 100,
        PayTo = "tip@example.test",
        InvoiceExpiry = TimeSpan.FromMinutes(10),
      },
    };

  public static PaymentAccept LightningAccept(PaymentGateOutcome paymentGateOutcome)
  {
    PaymentRequiredPayload paymentRequiredPayload = paymentGateOutcome switch
    {
      PaymentChallenge paymentChallenge => paymentChallenge.PaymentRequiredPayload,
      PaymentRejected paymentRejected => paymentRejected.PaymentRequiredPayload,
      _ => throw new InvalidOperationException("Expected a 402 outcome, got " + paymentGateOutcome.GetType().Name),
    };
    return paymentRequiredPayload.Accepts.Single(static paymentAccept => paymentAccept.Network == LightningExactOptions.Bip122Mainnet);
  }

  public static string Invoice(PaymentAccept paymentAccept) => paymentAccept.ExtraJsonObject!["invoice"]!.GetValue<string>();

  public static string PaymentHash(string invoice) => Bolt11Invoice.TryParse(invoice)!.PaymentHash;

  public static string Signature(PaymentAccept paymentAccept, string invoice, int x402Version = 2, bool echoAcceptedInvoice = true)
  {
    JsonObject acceptedJsonObject = JsonSerializer.SerializeToNode(paymentAccept)!.AsObject();
    if (!echoAcceptedInvoice)
    {
      acceptedJsonObject.Remove("extra");
    }

    JsonObject signatureJsonObject = new()
    {
      ["x402Version"] = x402Version,
      ["accepted"] = acceptedJsonObject,
      ["payload"] = new JsonObject { ["invoice"] = invoice },
    };
    return Convert.ToBase64String(Encoding.UTF8.GetBytes(signatureJsonObject.ToJsonString()));
  }

  public async Task<PaymentAccept> ChallengeAsync() =>
    LightningAccept(await PaymentGate.EvaluateAsync(Options(), paymentSignatureHeader: null));
}

internal class Challenge
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Challenge>();

  public static async Task Unpaid_402_offers_eip155_then_bip122_with_a_fresh_invoice()
  {
    ExactFixture exactFixture = new();

    PaymentChallenge paymentChallenge = (await exactFixture.PaymentGate.EvaluateAsync(ExactFixture.Options(), paymentSignatureHeader: null))
      .ShouldBeOfType<PaymentChallenge>();

    paymentChallenge.PaymentRequiredPayload.Accepts.Select(static paymentAccept => paymentAccept.Network)
      .ShouldBe(["eip155:84532", LightningExactOptions.Bip122Mainnet]);
    PaymentAccept lightningPaymentAccept = paymentChallenge.PaymentRequiredPayload.Accepts[1];
    lightningPaymentAccept.Scheme.ShouldBe("exact");
    lightningPaymentAccept.Amount.ShouldBe("100000");
    lightningPaymentAccept.Asset.ShouldBe("BTC");
    lightningPaymentAccept.PayTo.ShouldBe("tip@example.test");
    lightningPaymentAccept.MaxTimeoutSeconds.ShouldBe(600);
    lightningPaymentAccept.ExtraJsonObject!["paymentMethod"]!.GetValue<string>().ShouldBe("lightning");
    Bolt11Invoice bolt11Invoice = Bolt11Invoice.TryParse(ExactFixture.Invoice(lightningPaymentAccept)).ShouldNotBeNull();
    bolt11Invoice.AmountMsats.ShouldBe(100_000);
    exactFixture.FakeExactWallet.Invoices.ContainsKey(bolt11Invoice.PaymentHash).ShouldBeTrue();

    using var headerJsonDocument = JsonDocument.Parse(PaymentChallengeBuilder.TryDecodeHeaderPayload(paymentChallenge.PaymentRequiredHeader)!);
    JsonElement acceptsJsonElement = headerJsonDocument.RootElement.GetProperty("accepts");
    acceptsJsonElement.GetArrayLength().ShouldBe(2);
    acceptsJsonElement[1].GetProperty("extra").GetProperty("invoice").GetString().ShouldBe(ExactFixture.Invoice(lightningPaymentAccept));
    acceptsJsonElement[1].GetProperty("amount").GetString().ShouldBe("100000");
  }

  public static async Task Wallet_down_402_keeps_the_eip155_accept()
  {
    ExactFixture exactFixture = new();
    exactFixture.FakeExactWallet.Down = true;

    PaymentChallenge paymentChallenge = (await exactFixture.PaymentGate.EvaluateAsync(ExactFixture.Options(), paymentSignatureHeader: null))
      .ShouldBeOfType<PaymentChallenge>();

    paymentChallenge.PaymentRequiredPayload.Accepts.Select(static paymentAccept => paymentAccept.Network).ShouldBe(["eip155:84532"]);
  }

  public static async Task Invoice_for_another_amount_is_left_out()
  {
    ExactFixture exactFixture = new();
    exactFixture.FakeExactWallet.AmountMsatsOverride = 1_000;

    PaymentChallenge paymentChallenge = (await exactFixture.PaymentGate.EvaluateAsync(ExactFixture.Options(), paymentSignatureHeader: null))
      .ShouldBeOfType<PaymentChallenge>();

    paymentChallenge.PaymentRequiredPayload.Accepts.Count.ShouldBe(1);
  }

  public static async Task Denied_permit_leaves_lightning_out_without_a_wallet_call()
  {
    ExactFixture exactFixture = new(new DenyingInvoicePermit());

    PaymentChallenge paymentChallenge = (await exactFixture.PaymentGate.EvaluateAsync(ExactFixture.Options(), paymentSignatureHeader: null))
      .ShouldBeOfType<PaymentChallenge>();

    paymentChallenge.PaymentRequiredPayload.Accepts.Count.ShouldBe(1);
    exactFixture.FakeExactWallet.MakeInvoiceCalls.ShouldBe(0);
  }

  public static async Task No_lightning_options_is_the_x402_path_unchanged()
  {
    ExactFixture exactFixture = new();

    PaymentChallenge paymentChallenge = (await exactFixture.PaymentGate.EvaluateAsync(
        PaymentOptions.CreateTestnetDefaults(ExactFixture.PayTo, "/api/tip"),
        paymentSignatureHeader: null))
      .ShouldBeOfType<PaymentChallenge>();

    paymentChallenge.PaymentRequiredPayload.Accepts.Count.ShouldBe(1);
    exactFixture.FakeExactWallet.MakeInvoiceCalls.ShouldBe(0);
  }
}

internal class Settle
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Settle>();

  public static async Task Paid_invoice_settles_through_lookup_invoice_not_the_facilitator()
  {
    ExactFixture exactFixture = new();
    PaymentAccept lightningPaymentAccept = await exactFixture.ChallengeAsync();
    string invoice = ExactFixture.Invoice(lightningPaymentAccept);
    string paymentHash = ExactFixture.PaymentHash(invoice);
    exactFixture.FakeExactWallet.Pay(paymentHash);

    PaymentSettled paymentSettled = (await exactFixture.PaymentGate.EvaluateAsync(ExactFixture.Options(), ExactFixture.Signature(lightningPaymentAccept, invoice)))
      .ShouldBeOfType<PaymentSettled>();

    paymentSettled.FacilitatorSettleResult.Transaction.ShouldBe(paymentHash);
    paymentSettled.FacilitatorSettleResult.Network.ShouldBe(LightningExactOptions.Bip122Mainnet);
    paymentSettled.FacilitatorSettleResult.Payer.ShouldBeNull();
    exactFixture.FakeExactWallet.LookupInvoiceCalls.ShouldBe(1);
    exactFixture.MockFacilitator.VerifyCalls.ShouldBe(0);
    exactFixture.MockFacilitator.SettleCalls.ShouldBe(0);
    using var responseJsonDocument = JsonDocument.Parse(PaymentChallengeBuilder.TryDecodeHeaderPayload(paymentSettled.PaymentResponseHeader)!);
    responseJsonDocument.RootElement.GetProperty("transaction").GetString().ShouldBe(paymentHash);
  }

  public static async Task Replay_of_a_settled_invoice_is_refused_and_shares_the_mpp_key()
  {
    ExactFixture exactFixture = new();
    PaymentAccept lightningPaymentAccept = await exactFixture.ChallengeAsync();
    string invoice = ExactFixture.Invoice(lightningPaymentAccept);
    string paymentHash = ExactFixture.PaymentHash(invoice);
    exactFixture.FakeExactWallet.Pay(paymentHash);
    string signature = ExactFixture.Signature(lightningPaymentAccept, invoice);
    (await exactFixture.PaymentGate.EvaluateAsync(ExactFixture.Options(), signature)).ShouldBeOfType<PaymentSettled>();

    PaymentRejected paymentRejected = (await exactFixture.PaymentGate.EvaluateAsync(ExactFixture.Options(), signature))
      .ShouldBeOfType<PaymentRejected>();

    paymentRejected.Reason.ShouldBe("payment_reference_already_used");
    exactFixture.FakeExactWallet.LookupInvoiceCalls.ShouldBe(1);
    (await exactFixture.InMemoryPaymentReferenceStore.IsConsumedAsync(LightningChargeOptions.MethodName + ":" + paymentHash)).ShouldBeTrue();
  }

  public static async Task Unpaid_invoice_is_payment_not_received_with_a_fresh_invoice()
  {
    ExactFixture exactFixture = new();
    PaymentAccept lightningPaymentAccept = await exactFixture.ChallengeAsync();
    string invoice = ExactFixture.Invoice(lightningPaymentAccept);

    PaymentRejected paymentRejected = (await exactFixture.PaymentGate.EvaluateAsync(ExactFixture.Options(), ExactFixture.Signature(lightningPaymentAccept, invoice)))
      .ShouldBeOfType<PaymentRejected>();

    paymentRejected.Reason.ShouldBe("payment_not_received");
    ExactFixture.Invoice(ExactFixture.LightningAccept(paymentRejected)).ShouldNotBe(invoice);
    (await exactFixture.InMemoryPaymentReferenceStore.IsConsumedAsync(LightningChargeOptions.MethodName + ":" + ExactFixture.PaymentHash(invoice))).ShouldBeFalse();
  }

  public static async Task Expired_invoice_is_refused_even_when_paid()
  {
    ExactFixture exactFixture = new();
    PaymentAccept lightningPaymentAccept = await exactFixture.ChallengeAsync();
    string invoice = ExactFixture.Invoice(lightningPaymentAccept);
    exactFixture.FakeExactWallet.Pay(ExactFixture.PaymentHash(invoice));
    exactFixture.ManualTimeProvider.UtcNow = ExactFixture.Start.AddMinutes(11);

    PaymentRejected paymentRejected = (await exactFixture.PaymentGate.EvaluateAsync(ExactFixture.Options(), ExactFixture.Signature(lightningPaymentAccept, invoice)))
      .ShouldBeOfType<PaymentRejected>();

    paymentRejected.Reason.ShouldBe("expired");
  }

  public static async Task Invoice_for_another_amount_is_amount_mismatch_without_a_wallet_call()
  {
    ExactFixture exactFixture = new();
    PaymentAccept lightningPaymentAccept = await exactFixture.ChallengeAsync();
    string cheapInvoice = Bolt11TestEncoder.Encode("bc", 1_000, SHA256.HashData([1, 2, 3]), ExactFixture.Start, TimeSpan.FromMinutes(10));

    PaymentRejected paymentRejected = (await exactFixture.PaymentGate.EvaluateAsync(ExactFixture.Options(), ExactFixture.Signature(lightningPaymentAccept, cheapInvoice, echoAcceptedInvoice: false)))
      .ShouldBeOfType<PaymentRejected>();

    paymentRejected.Reason.ShouldBe("amount_mismatch");
    exactFixture.FakeExactWallet.LookupInvoiceCalls.ShouldBe(0);
  }

  public static async Task Invoice_this_wallet_never_issued_cannot_pay()
  {
    ExactFixture exactFixture = new();
    PaymentAccept lightningPaymentAccept = await exactFixture.ChallengeAsync();
    string foreignInvoice = Bolt11TestEncoder.Encode("bc", 100_000, SHA256.HashData([4, 5, 6]), ExactFixture.Start, TimeSpan.FromMinutes(10));

    PaymentRejected paymentRejected = (await exactFixture.PaymentGate.EvaluateAsync(ExactFixture.Options(), ExactFixture.Signature(lightningPaymentAccept, foreignInvoice, echoAcceptedInvoice: false)))
      .ShouldBeOfType<PaymentRejected>();

    paymentRejected.Reason.ShouldBe("nwc_lookup_failed");
  }

  public static async Task Payload_invoice_that_differs_from_the_accepted_invoice_is_invoice_mismatch()
  {
    ExactFixture exactFixture = new();
    PaymentAccept firstPaymentAccept = await exactFixture.ChallengeAsync();
    PaymentAccept secondPaymentAccept = await exactFixture.ChallengeAsync();

    PaymentRejected paymentRejected = (await exactFixture.PaymentGate.EvaluateAsync(ExactFixture.Options(), ExactFixture.Signature(firstPaymentAccept, ExactFixture.Invoice(secondPaymentAccept))))
      .ShouldBeOfType<PaymentRejected>();

    paymentRejected.Reason.ShouldBe("invoice_mismatch");
  }

  public static async Task Wrong_x402_version_is_invalid_version()
  {
    ExactFixture exactFixture = new();
    PaymentAccept lightningPaymentAccept = await exactFixture.ChallengeAsync();

    PaymentRejected paymentRejected = (await exactFixture.PaymentGate.EvaluateAsync(ExactFixture.Options(), ExactFixture.Signature(lightningPaymentAccept, ExactFixture.Invoice(lightningPaymentAccept), x402Version: 1)))
      .ShouldBeOfType<PaymentRejected>();

    paymentRejected.Reason.ShouldBe("invalid_version");
  }

  public static async Task Eip155_signature_still_goes_to_the_facilitator()
  {
    ExactFixture exactFixture = new();
    PaymentChallenge paymentChallenge = (await exactFixture.PaymentGate.EvaluateAsync(ExactFixture.Options(), paymentSignatureHeader: null))
      .ShouldBeOfType<PaymentChallenge>();
    JsonObject signatureJsonObject = new()
    {
      ["x402Version"] = 2,
      ["accepted"] = JsonSerializer.SerializeToNode(paymentChallenge.PaymentRequiredPayload.Accepts[0]),
      ["payload"] = new JsonObject { ["signature"] = "0xabc" },
    };

    PaymentRejected paymentRejected = (await exactFixture.PaymentGate.EvaluateAsync(ExactFixture.Options(), Convert.ToBase64String(Encoding.UTF8.GetBytes(signatureJsonObject.ToJsonString()))))
      .ShouldBeOfType<PaymentRejected>();

    paymentRejected.Reason.ShouldBe("invalid_payload");

    exactFixture.MockFacilitator.VerifyCalls.ShouldBe(1);
    exactFixture.FakeExactWallet.LookupInvoiceCalls.ShouldBe(0);
  }
}
