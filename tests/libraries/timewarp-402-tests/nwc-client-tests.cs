#region Purpose
// NwcClient against a fake relay and wallet: make_invoice and lookup_invoice round trips, encryption choice and fallback, relay failover, timeouts, wallet errors, and forged replies.
#endregion

#region Design
// FakeNwcRelay speaks NIP-01 and NIP-47 like a relay in front of Alby Hub, so these run the
// client's real signing, encryption, and reply checks with no network. Timeouts are shortened so
// the silent-relay cases stay fast. A new client per test, because the client caches the
// negotiated encryption per wallet.
#endregion

namespace NwcClient_;

internal class Calls
{
  private const string FirstRelay = "wss://relay-one.example.test";

  private const string SecondRelay = "wss://relay-two.example.test";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Calls>();

  public static async Task Make_invoice_uses_nip44_when_the_wallet_advertises_it()
  {
    (FakeNwcRelay fakeNwcRelay, NwcClient nwcClient, NwcConnection nwcConnection) = Arrange(FirstRelay);

    NwcInvoice nwcInvoice = await nwcClient.MakeInvoiceAsync(nwcConnection, new NwcMakeInvoiceRequest(21_000, "tip", TimeSpan.FromMinutes(6)));

    Bolt11Invoice bolt11Invoice = Bolt11Invoice.TryParse(nwcInvoice.Invoice).ShouldNotBeNull();
    bolt11Invoice.AmountMsats.ShouldBe(21_000);
    nwcInvoice.PaymentHash.ShouldBe(bolt11Invoice.PaymentHash);
    nwcInvoice.AmountMsats.ShouldBe(21_000);
    nwcInvoice.ExpiresAt.ShouldNotBeNull();
    (string relay, string method, NwcEncryption nwcEncryption, JsonObject paramsJsonObject) = fakeNwcRelay.RequestConcurrentQueue.Single();
    relay.ShouldBe(FirstRelay);
    method.ShouldBe("make_invoice");
    nwcEncryption.ShouldBe(NwcEncryption.Nip44V2);
    paramsJsonObject["amount"]!.GetValue<long>().ShouldBe(21_000);
    paramsJsonObject["description"]!.GetValue<string>().ShouldBe("tip");
    paramsJsonObject["expiry"]!.GetValue<long>().ShouldBe(360);
  }

  public static async Task Make_invoice_uses_nip04_when_the_wallet_has_no_info_event()
  {
    (FakeNwcRelay fakeNwcRelay, NwcClient nwcClient, NwcConnection nwcConnection) = Arrange(FirstRelay);
    fakeNwcRelay.AdvertisedEncryption = null;

    await nwcClient.MakeInvoiceAsync(nwcConnection, new NwcMakeInvoiceRequest(1000, null, TimeSpan.FromMinutes(5)));

    fakeNwcRelay.RequestConcurrentQueue.Single().NwcEncryption.ShouldBe(NwcEncryption.Nip04);
  }

  public static async Task Unsupported_encryption_falls_back_to_the_other_scheme()
  {
    (FakeNwcRelay fakeNwcRelay, NwcClient nwcClient, NwcConnection nwcConnection) = Arrange(FirstRelay);
    fakeNwcRelay.AcceptedEncryptions.Remove(NwcEncryption.Nip44V2);

    NwcInvoice nwcInvoice = await nwcClient.MakeInvoiceAsync(nwcConnection, new NwcMakeInvoiceRequest(1000, null, TimeSpan.FromMinutes(5)));

    nwcInvoice.Invoice.ShouldStartWith("lnbc");
    fakeNwcRelay.RequestConcurrentQueue.Select(static request => request.NwcEncryption).ShouldBe([NwcEncryption.Nip44V2, NwcEncryption.Nip04]);
  }

  public static async Task A_down_relay_moves_to_the_next_one()
  {
    (FakeNwcRelay fakeNwcRelay, NwcClient nwcClient, NwcConnection nwcConnection) = Arrange(FirstRelay, SecondRelay);
    fakeNwcRelay.DownRelays.Add(FirstRelay);

    await nwcClient.MakeInvoiceAsync(nwcConnection, new NwcMakeInvoiceRequest(1000, null, TimeSpan.FromMinutes(5)));

    fakeNwcRelay.RequestConcurrentQueue.Single().Relay.ShouldBe(SecondRelay);
  }

  public static async Task A_silent_relay_times_out_and_the_next_one_answers()
  {
    (FakeNwcRelay fakeNwcRelay, NwcClient nwcClient, NwcConnection nwcConnection) = Arrange(FirstRelay, SecondRelay);
    fakeNwcRelay.SilentRelays.Add(FirstRelay);

    await nwcClient.MakeInvoiceAsync(nwcConnection, new NwcMakeInvoiceRequest(1000, null, TimeSpan.FromMinutes(5)));

    fakeNwcRelay.RequestConcurrentQueue.Single().Relay.ShouldBe(SecondRelay);
  }

  public static async Task Every_relay_down_throws_without_the_secret()
  {
    (FakeNwcRelay fakeNwcRelay, NwcClient nwcClient, NwcConnection nwcConnection) = Arrange(FirstRelay, SecondRelay);
    fakeNwcRelay.DownRelays.Add(FirstRelay);
    fakeNwcRelay.SilentRelays.Add(SecondRelay);

    NwcException nwcException = await Should.ThrowAsync<NwcException>(() => nwcClient.MakeInvoiceAsync(nwcConnection, new NwcMakeInvoiceRequest(1000, null, TimeSpan.FromMinutes(5))));

    nwcException.Code.ShouldBe(NwcException.RelayUnavailable);
    nwcException.FromWallet.ShouldBeFalse();
    nwcException.Message.ShouldContain("relay-one.example.test");
    nwcException.Message.ShouldContain(NwcException.Timeout);
    nwcException.Message.ShouldNotContain(FakeNwcRelay.ClientSecretHex);
  }

  public static async Task Wallet_error_is_final_and_names_the_code()
  {
    (FakeNwcRelay fakeNwcRelay, NwcClient nwcClient, NwcConnection nwcConnection) = Arrange(FirstRelay, SecondRelay);
    fakeNwcRelay.ErrorCode = "RESTRICTED";

    NwcException nwcException = await Should.ThrowAsync<NwcException>(() => nwcClient.MakeInvoiceAsync(nwcConnection, new NwcMakeInvoiceRequest(1000, null, TimeSpan.FromMinutes(5))));

    nwcException.Code.ShouldBe("RESTRICTED");
    nwcException.FromWallet.ShouldBeTrue();
    fakeNwcRelay.RequestConcurrentQueue.Select(static request => request.Relay).ShouldBe([FirstRelay]);
  }

  public static async Task A_reply_not_signed_by_the_wallet_is_ignored()
  {
    (FakeNwcRelay fakeNwcRelay, NwcClient nwcClient, NwcConnection nwcConnection) = Arrange(FirstRelay);
    fakeNwcRelay.ForgeResponses = true;

    NwcException nwcException = await Should.ThrowAsync<NwcException>(() => nwcClient.MakeInvoiceAsync(nwcConnection, new NwcMakeInvoiceRequest(1000, null, TimeSpan.FromMinutes(5))));

    nwcException.Code.ShouldBe(NwcException.RelayUnavailable);
    nwcException.Message.ShouldContain(NwcException.Timeout);
  }

  public static async Task Lookup_invoice_reads_state_and_preimage()
  {
    (FakeNwcRelay fakeNwcRelay, NwcClient nwcClient, NwcConnection nwcConnection) = Arrange(FirstRelay);
    NwcInvoice nwcInvoice = await nwcClient.MakeInvoiceAsync(nwcConnection, new NwcMakeInvoiceRequest(1000, null, TimeSpan.FromMinutes(5)));

    NwcInvoiceLookup nwcInvoiceLookup = await nwcClient.LookupInvoiceAsync(nwcConnection, nwcInvoice.PaymentHash);

    nwcInvoiceLookup.Settled.ShouldBeTrue();
    nwcInvoiceLookup.PaymentHash.ShouldBe(nwcInvoice.PaymentHash);
    nwcInvoiceLookup.Preimage.ShouldBe(fakeNwcRelay.Preimages[nwcInvoice.PaymentHash]);
  }

  private static (FakeNwcRelay FakeNwcRelay, NwcClient NwcClient, NwcConnection NwcConnection) Arrange(params string[] relays)
  {
    FakeNwcRelay fakeNwcRelay = new(global::System.TimeProvider.System);
    NwcClient nwcClient = new(fakeNwcRelay, global::System.TimeProvider.System)
    {
      RequestTimeout = TimeSpan.FromMilliseconds(400),
      InfoTimeout = TimeSpan.FromMilliseconds(200),
    };
    return (fakeNwcRelay, nwcClient, NwcConnection.Parse(FakeNwcRelay.ConnectionString(relays)));
  }
}
