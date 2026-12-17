#region Purpose
// The x402 exact scheme on a bip122 network: a fresh BOLT11 in the accept's extra, settled by NWC lookup_invoice on the server's own wallet.
#endregion

#region Design
// Task 309, ported from timewarp-software worker/lightning.js (LightningExactServerScheme,
// verifyLightning, settleLightning; the getAlby x402 facilitator flow). The buyer pays the BOLT11
// out of band and retries with PAYMENT-SIGNATURE {x402Version: 2, accepted: <the bip122 accept>,
// payload: {invoice}}. No facilitator is involved: the server's own receive-only NWC wallet is the
// source of truth, through the existing INwcClient (the 575-009 client; this type writes no second
// one).
//
// BuildAcceptAsync (402 path only): takes an invoice permit when the host supplies one, asks the
// wallet for AmountMsats with the configured expiry, and returns the accept only when the BOLT11
// decodes and agrees with the price, the network, and the wallet's payment_hash. Any wallet
// failure, timeout, denied permit (the permit logs its own denial), or disagreement returns null and the 402 goes out without the
// Lightning accept (the eip155 accept and MPP are unaffected), as the software tip jar does.
//
// SettleAsync (paid retry): the routing test IsLightningPayload is accepted.network equal to the
// configured bip122 network. Then, in order: x402Version must match; payload.invoice must be a
// BOLT11 for the configured network and amount (decoded here, so its payment hash is the lookup
// key); an accepted.extra.invoice that differs is refused; a payment hash already spent is refused
// before any wallet call; lookup_invoice on that hash must find the invoice on this wallet (so an
// invoice someone else issued can never pay), with the same invoice and amount when the wallet
// reports them; an expired invoice is refused; an unsettled one is payment_not_received; and the
// replay key is spent atomically last. Reason strings are the software's (invalid_version,
// missing_invoice, invoice_mismatch, amount_mismatch, nwc_lookup_failed, expired,
// payment_not_received) plus network_mismatch, invalid_invoice, and
// payment_reference_already_used.
//
// Replay key: lightning:<payment hash>, the same key the MPP lightning method spends, so one paid
// invoice buys one call across both rails (the software tip jar has no replay store). The
// settlement's transaction is the payment hash and payer is null (a Lightning payment names none).
// Settling never reads the preimage, which is a bearer secret.
#endregion

namespace TimeWarp.X402;

public sealed partial class LightningExactScheme
{
  public const string ExactScheme = "exact";

  public const string BtcAsset = "BTC";

  public const string PaymentMethod = "lightning";

  private readonly INwcClient NwcClient;
  private readonly IPaymentReferenceStore PaymentReferenceStore;
  private readonly ILightningInvoicePermit? LightningInvoicePermit;
  private readonly TimeProvider TimeProvider;
  private readonly ILogger<LightningExactScheme> Logger;

  public LightningExactScheme(
    INwcClient nwcClient,
    IPaymentReferenceStore paymentReferenceStore,
    ILightningInvoicePermit? lightningInvoicePermit = null,
    TimeProvider? timeProvider = null,
    ILogger<LightningExactScheme>? logger = null)
  {
    NwcClient = nwcClient ?? throw new ArgumentNullException(nameof(nwcClient));
    PaymentReferenceStore = paymentReferenceStore ?? throw new ArgumentNullException(nameof(paymentReferenceStore));
    LightningInvoicePermit = lightningInvoicePermit;
    TimeProvider = timeProvider ?? TimeProvider.System;
    Logger = logger ?? NullLogger<LightningExactScheme>.Instance;
  }

  public static string ReplayKey(string paymentHash) => LightningChargeOptions.MethodName + ":" + paymentHash;

  public static bool IsOffered(PaymentOptions paymentOptions)
  {
    ArgumentNullException.ThrowIfNull(paymentOptions);
    return paymentOptions.LightningExactOptions is { IsOfferable: true };
  }

  public static bool IsLightningPayload(JsonElement paymentPayload, LightningExactOptions lightningExactOptions)
  {
    ArgumentNullException.ThrowIfNull(lightningExactOptions);
    return paymentPayload.ValueKind == JsonValueKind.Object
      && paymentPayload.TryGetProperty("accepted", out JsonElement acceptedJsonElement)
      && string.Equals(ReadString(acceptedJsonElement, "network"), lightningExactOptions.Network, StringComparison.Ordinal);
  }

  public async Task<PaymentAccept?> BuildAcceptAsync(PaymentOptions paymentOptions, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(paymentOptions);
    if (!IsOffered(paymentOptions))
    {
      return null;
    }

    LightningExactOptions lightningExactOptions = paymentOptions.LightningExactOptions!;
    IDisposable? leaseDisposable = null;
    if (LightningInvoicePermit is not null)
    {
      leaseDisposable = LightningInvoicePermit.TryAcquire();
      if (leaseDisposable is null)
      {
        return null;
      }
    }

    NwcInvoice nwcInvoice;
    using (leaseDisposable)
    {
      using var timeoutCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
      timeoutCancellationTokenSource.CancelAfter(lightningExactOptions.WalletTimeout);
      try
      {
        nwcInvoice = await NwcClient.MakeInvoiceAsync(
            lightningExactOptions.NwcConnection,
            new NwcMakeInvoiceRequest(lightningExactOptions.AmountMsats, paymentOptions.Description, lightningExactOptions.InvoiceExpiry),
            timeoutCancellationTokenSource.Token)
          .ConfigureAwait(false);
      }
      catch (NwcException nwcException)
      {
        LogAcceptLeftOut(Logger, $"NWC make_invoice failed ({nwcException.Code})");
        return null;
      }
      catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
      {
        LogAcceptLeftOut(Logger, "NWC make_invoice did not finish within the wallet timeout");
        return null;
      }
    }

    var bolt11Invoice = Bolt11Invoice.TryParse(nwcInvoice.Invoice);
    DateTimeOffset now = TimeProvider.GetUtcNow();
    string? problem = bolt11Invoice is null ? "the invoice is not BOLT11"
      : bolt11Invoice.AmountMsats != lightningExactOptions.AmountMsats ? "the invoice amount differs from the price"
      : !string.Equals(bolt11Invoice.Network, LightningExactOptions.ToInvoiceNetwork(lightningExactOptions.Network), StringComparison.Ordinal) ? "the invoice network differs from the configured network"
      : nwcInvoice.PaymentHash.Length > 0 && !string.Equals(nwcInvoice.PaymentHash, bolt11Invoice.PaymentHash, StringComparison.Ordinal) ? "the wallet payment_hash differs from the invoice"
      : bolt11Invoice.ExpiresAt <= now ? "the invoice is already expired"
      : null;
    if (problem is not null)
    {
      LogAcceptLeftOut(Logger, problem);
      return null;
    }

    return new PaymentAccept
    {
      Scheme = ExactScheme,
      Network = lightningExactOptions.Network,
      PayTo = string.IsNullOrWhiteSpace(lightningExactOptions.PayTo) ? nwcInvoice.Invoice : lightningExactOptions.PayTo,
      Price = lightningExactOptions.AmountSats.ToString(CultureInfo.InvariantCulture) + " sats",
      Amount = lightningExactOptions.AmountMsats.ToString(CultureInfo.InvariantCulture),
      Asset = BtcAsset,
      Description = paymentOptions.Description,
      MimeType = paymentOptions.MimeType,
      MaxTimeoutSeconds = (int)Math.Max(1, Math.Min(int.MaxValue, (bolt11Invoice!.ExpiresAt - now).TotalSeconds)),
      ExtraJsonObject = new JsonObject
      {
        ["paymentMethod"] = PaymentMethod,
        ["invoice"] = nwcInvoice.Invoice,
      },
    };
  }

  public async Task<FacilitatorSettleResult> SettleAsync(
    PaymentOptions paymentOptions,
    JsonElement paymentPayload,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(paymentOptions);
    LightningExactOptions? lightningExactOptions = paymentOptions.LightningExactOptions;
    if (lightningExactOptions is not { IsOfferable: true })
    {
      return Failed("lightning_not_offered", paymentOptions.Network);
    }

    string network = lightningExactOptions.Network;
    if (!IsLightningPayload(paymentPayload, lightningExactOptions))
    {
      return Failed("network_mismatch", network);
    }

    if (!paymentPayload.TryGetProperty("x402Version", out JsonElement versionJsonElement)
      || versionJsonElement.ValueKind != JsonValueKind.Number
      || !versionJsonElement.TryGetInt32(out int x402Version)
      || x402Version != paymentOptions.X402Version)
    {
      return Failed("invalid_version", network);
    }

    string? invoice = paymentPayload.TryGetProperty("payload", out JsonElement innerPayloadJsonElement)
      ? ReadString(innerPayloadJsonElement, "invoice")
      : null;
    if (string.IsNullOrWhiteSpace(invoice))
    {
      return Failed("missing_invoice", network);
    }

    var bolt11Invoice = Bolt11Invoice.TryParse(invoice);
    if (bolt11Invoice is null)
    {
      return Failed("invalid_invoice", network);
    }

    if (!string.Equals(bolt11Invoice.Network, LightningExactOptions.ToInvoiceNetwork(network), StringComparison.Ordinal))
    {
      return Failed("network_mismatch", network);
    }

    if (bolt11Invoice.AmountMsats != lightningExactOptions.AmountMsats)
    {
      return Failed("amount_mismatch", network);
    }

    string? acceptedInvoice = paymentPayload.GetProperty("accepted").TryGetProperty("extra", out JsonElement extraJsonElement)
      ? ReadString(extraJsonElement, "invoice")
      : null;
    if (acceptedInvoice is not null && !SameInvoice(acceptedInvoice, invoice))
    {
      return Failed("invoice_mismatch", network);
    }

    string paymentHash = bolt11Invoice.PaymentHash;
    string replayKey = ReplayKey(paymentHash);
    if (await PaymentReferenceStore.IsConsumedAsync(replayKey, cancellationToken).ConfigureAwait(false))
    {
      return Failed("payment_reference_already_used", network);
    }

    NwcInvoiceLookup nwcInvoiceLookup;
    using (var timeoutCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
    {
      timeoutCancellationTokenSource.CancelAfter(lightningExactOptions.WalletTimeout);
      try
      {
        nwcInvoiceLookup = await NwcClient
          .LookupInvoiceAsync(lightningExactOptions.NwcConnection, paymentHash, timeoutCancellationTokenSource.Token)
          .ConfigureAwait(false);
      }
      catch (NwcException nwcException)
      {
        LogLookupFailed(Logger, nwcException.Code);
        return Failed("nwc_lookup_failed", network);
      }
      catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
      {
        LogLookupFailed(Logger, NwcException.Timeout);
        return Failed("nwc_lookup_failed", network);
      }
    }

    if (!string.IsNullOrEmpty(nwcInvoiceLookup.Invoice) && !SameInvoice(nwcInvoiceLookup.Invoice, invoice))
    {
      return Failed("invoice_mismatch", network);
    }

    if (nwcInvoiceLookup.AmountMsats is long amountMsats && amountMsats != lightningExactOptions.AmountMsats)
    {
      return Failed("amount_mismatch", network);
    }

    DateTimeOffset expiresAt = nwcInvoiceLookup.ExpiresAt ?? bolt11Invoice.ExpiresAt;
    if (expiresAt < TimeProvider.GetUtcNow())
    {
      return Failed("expired", network);
    }

    if (!nwcInvoiceLookup.Settled)
    {
      return Failed("payment_not_received", network);
    }

    if (!await PaymentReferenceStore.TryConsumeAsync(replayKey, cancellationToken).ConfigureAwait(false))
    {
      return Failed("payment_reference_already_used", network);
    }

    return new FacilitatorSettleResult
    {
      Success = true,
      Transaction = paymentHash,
      Network = network,
    };
  }

  private static FacilitatorSettleResult Failed(string reason, string network) =>
    new()
    {
      Success = false,
      ErrorReason = reason,
      Network = network,
    };

  private static bool SameInvoice(string left, string right) =>
    string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);

  private static string? ReadString(JsonElement jsonElement, string name) =>
    jsonElement.ValueKind == JsonValueKind.Object
      && jsonElement.TryGetProperty(name, out JsonElement valueJsonElement)
      && valueJsonElement.ValueKind == JsonValueKind.String
      ? valueJsonElement.GetString()
      : null;

  [LoggerMessage(EventId = 3090001, Level = LogLevel.Warning, Message = "x402 Lightning accept left out: {Problem}")]
  private static partial void LogAcceptLeftOut(ILogger logger, string problem);

  [LoggerMessage(EventId = 3090002, Level = LogLevel.Warning, Message = "x402 Lightning settle failed: NWC lookup_invoice ({Code})")]
  private static partial void LogLookupFailed(ILogger logger, string code);
}
