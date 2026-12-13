#region Purpose
// Receive-only NIP-47 client (a .NET port of timewarp-software worker/nwc.js): make_invoice and lookup_invoice over Nostr relays.
#endregion

#region Design
// Per call, relays are tried one at a time in connection order; each try has RequestTimeout.
// A transport failure (connect error, relay closed or rejected the event, timeout, an unreadable
// reply) moves to the next relay; a wallet error reply is final and is thrown as NwcException
// with FromWallet, since every relay reaches the same wallet. After the last relay the call
// throws RELAY_UNAVAILABLE naming the relays and codes, never the secret.
// Encryption: the wallet's replaceable info event (kind 13194) is read on its own short
// connection (InfoTimeout; cancelling a WebSocket read aborts the socket, so the request does not
// share it). An "encryption" tag naming nip44_v2 picks NIP-44 v2; no tag, no event, or an info
// failure picks NIP-04, as NIP-47 says for wallets that predate the tag. A found result is cached
// per wallet pubkey for the process, so a 402 normally costs one connection. If the wallet still
// answers UNSUPPORTED_ENCRYPTION the request is sent once more with the other scheme on the same
// relay and the cache follows.
// Request: kind 23194, content = encrypted {"method","params"}, tags p = wallet (plus
// ["encryption","nip44_v2"] for NIP-44), signed with the connection secret. The client
// subscribes to kind 23195 from the wallet tagged e = request id before publishing. A reply
// counts only when its id and BIP-340 signature check against the wallet pubkey (NIP-04 has no
// MAC, so the signature is what stops a relay from tampering) and it decrypts; it is decrypted
// with the request's scheme, then the other one.
#endregion

namespace TimeWarp.X402;

public sealed class NwcClient : INwcClient
{
  public const int InfoKind = 13194;

  public const int RequestKind = 23194;

  public const int ResponseKind = 23195;

  public const string Nip44V2Tag = "nip44_v2";

  public static readonly TimeSpan DefaultRequestTimeout = TimeSpan.FromSeconds(15);

  public static readonly TimeSpan DefaultInfoTimeout = TimeSpan.FromSeconds(3);

  private readonly INostrRelayConnector NostrRelayConnector;
  private readonly TimeProvider TimeProvider;
  private readonly ConcurrentDictionary<string, NwcEncryption> EncryptionByWallet = new(StringComparer.Ordinal);

  public NwcClient(INostrRelayConnector nostrRelayConnector, TimeProvider timeProvider)
  {
    NostrRelayConnector = nostrRelayConnector ?? throw new ArgumentNullException(nameof(nostrRelayConnector));
    TimeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
  }

  public TimeSpan RequestTimeout { get; init; } = DefaultRequestTimeout;

  public TimeSpan InfoTimeout { get; init; } = DefaultInfoTimeout;

  public async Task<NwcInvoice> MakeInvoiceAsync(NwcConnection nwcConnection, NwcMakeInvoiceRequest nwcMakeInvoiceRequest, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(nwcConnection);
    ArgumentNullException.ThrowIfNull(nwcMakeInvoiceRequest);
    ArgumentOutOfRangeException.ThrowIfLessThan(nwcMakeInvoiceRequest.AmountMsats, 1);
    JsonObject parametersJsonObject = new()
    {
      ["amount"] = nwcMakeInvoiceRequest.AmountMsats,
      ["expiry"] = (long)Math.Ceiling(nwcMakeInvoiceRequest.Expiry.TotalSeconds),
    };
    if (!string.IsNullOrWhiteSpace(nwcMakeInvoiceRequest.Description))
    {
      parametersJsonObject["description"] = nwcMakeInvoiceRequest.Description;
    }

    JsonElement result = await CallAsync(nwcConnection, "make_invoice", parametersJsonObject, cancellationToken).ConfigureAwait(false);
    string? invoice = ReadString(result, "invoice");
    if (string.IsNullOrWhiteSpace(invoice))
    {
      throw new NwcException(NwcException.InvalidResponse, "NWC make_invoice returned no invoice.", fromWallet: false);
    }

    return new NwcInvoice(
      invoice,
      ReadString(result, "payment_hash")?.ToLowerInvariant() ?? string.Empty,
      ReadInt64(result, "amount") ?? nwcMakeInvoiceRequest.AmountMsats,
      ReadUnixTime(result, "expires_at"));
  }

  public async Task<NwcInvoiceLookup> LookupInvoiceAsync(NwcConnection nwcConnection, string paymentHash, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(nwcConnection);
    ArgumentException.ThrowIfNullOrWhiteSpace(paymentHash);
    JsonElement result = await CallAsync(nwcConnection, "lookup_invoice", new JsonObject { ["payment_hash"] = paymentHash }, cancellationToken)
      .ConfigureAwait(false);
    return new NwcInvoiceLookup(
      ReadString(result, "payment_hash")?.ToLowerInvariant() ?? paymentHash,
      ReadString(result, "invoice"),
      ReadInt64(result, "amount"),
      ReadString(result, "state"),
      ReadUnixTime(result, "settled_at"),
      ReadString(result, "preimage"),
      ReadUnixTime(result, "expires_at"));
  }

  private async Task<JsonElement> CallAsync(NwcConnection nwcConnection, string method, JsonObject parametersJsonObject, CancellationToken cancellationToken)
  {
    List<string> failures = [];
    foreach (Uri relayUri in nwcConnection.Relays)
    {
      try
      {
        return await CallOnRelayAsync(nwcConnection, relayUri, method, parametersJsonObject, cancellationToken).ConfigureAwait(false);
      }
      catch (NwcException nwcException) when (!nwcException.FromWallet)
      {
        failures.Add(relayUri.Host + " " + nwcException.Code);
      }
      catch (WebSocketException)
      {
        failures.Add(relayUri.Host + " " + NwcException.RelayUnavailable);
      }
      catch (IOException)
      {
        failures.Add(relayUri.Host + " " + NwcException.RelayUnavailable);
      }
      catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
      {
        failures.Add(relayUri.Host + " " + NwcException.Timeout);
      }
    }

    throw new NwcException(
      NwcException.RelayUnavailable,
      "NWC " + method + " failed on every relay: " + string.Join("; ", failures) + ".",
      fromWallet: false);
  }

  private async Task<JsonElement> CallOnRelayAsync(NwcConnection nwcConnection, Uri relayUri, string method, JsonObject parametersJsonObject, CancellationToken cancellationToken)
  {
    NwcEncryption nwcEncryption = await NegotiateAsync(nwcConnection, relayUri, cancellationToken).ConfigureAwait(false);
    using var timeoutCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    timeoutCancellationTokenSource.CancelAfter(RequestTimeout);
    INostrRelaySession nostrRelaySession = await NostrRelayConnector.ConnectAsync(relayUri, timeoutCancellationTokenSource.Token).ConfigureAwait(false);
    await using (nostrRelaySession.ConfigureAwait(false))
    {
      try
      {
        return await RequestAsync(nostrRelaySession, nwcConnection, method, parametersJsonObject, nwcEncryption, timeoutCancellationTokenSource.Token).ConfigureAwait(false);
      }
      catch (NwcException nwcException) when (nwcException.FromWallet && nwcException.Code == NwcException.UnsupportedEncryption)
      {
        NwcEncryption otherNwcEncryption = nwcEncryption == NwcEncryption.Nip44V2 ? NwcEncryption.Nip04 : NwcEncryption.Nip44V2;
        JsonElement result = await RequestAsync(nostrRelaySession, nwcConnection, method, parametersJsonObject, otherNwcEncryption, timeoutCancellationTokenSource.Token)
          .ConfigureAwait(false);
        EncryptionByWallet[nwcConnection.WalletPubkey] = otherNwcEncryption;
        return result;
      }
    }
  }

  private async Task<NwcEncryption> NegotiateAsync(NwcConnection nwcConnection, Uri relayUri, CancellationToken cancellationToken)
  {
    if (EncryptionByWallet.TryGetValue(nwcConnection.WalletPubkey, out NwcEncryption cachedNwcEncryption))
    {
      return cachedNwcEncryption;
    }

    NostrEvent? infoNostrEvent;
    try
    {
      infoNostrEvent = await ReadInfoEventAsync(nwcConnection, relayUri, cancellationToken).ConfigureAwait(false);
    }
    catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
      return NwcEncryption.Nip04;
    }
    catch (WebSocketException)
    {
      return NwcEncryption.Nip04;
    }
    catch (IOException)
    {
      return NwcEncryption.Nip04;
    }

    if (infoNostrEvent is null)
    {
      return NwcEncryption.Nip04;
    }

    string[] advertised = (infoNostrEvent.FirstTagValue("encryption") ?? string.Empty)
      .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    NwcEncryption nwcEncryption = advertised.Contains(Nip44V2Tag, StringComparer.Ordinal) ? NwcEncryption.Nip44V2 : NwcEncryption.Nip04;
    EncryptionByWallet[nwcConnection.WalletPubkey] = nwcEncryption;
    return nwcEncryption;
  }

  private async Task<NostrEvent?> ReadInfoEventAsync(NwcConnection nwcConnection, Uri relayUri, CancellationToken cancellationToken)
  {
    using var infoCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    infoCancellationTokenSource.CancelAfter(InfoTimeout);
    CancellationToken infoCancellationToken = infoCancellationTokenSource.Token;
    INostrRelaySession nostrRelaySession = await NostrRelayConnector.ConnectAsync(relayUri, infoCancellationToken).ConfigureAwait(false);
    await using (nostrRelaySession.ConfigureAwait(false))
    {
      string subscriptionId = "info-" + Guid.NewGuid().ToString("N");
      JsonObject filterJsonObject = new()
      {
        ["kinds"] = new JsonArray(InfoKind),
        ["authors"] = new JsonArray(nwcConnection.WalletPubkey),
        ["limit"] = 1,
      };
      await nostrRelaySession.SendAsync(new JsonArray("REQ", subscriptionId, filterJsonObject).ToJsonString(), infoCancellationToken).ConfigureAwait(false);
      while (true)
      {
        string? message = await nostrRelaySession.ReceiveAsync(infoCancellationToken).ConfigureAwait(false);
        if (message is null)
        {
          return null;
        }

        using JsonDocument? jsonDocument = TryParse(message);
        if (jsonDocument is null || !TryReadFrame(jsonDocument.RootElement, out string? frameType, out string? frameSubscriptionId))
        {
          continue;
        }

        if (!string.Equals(frameSubscriptionId, subscriptionId, StringComparison.Ordinal))
        {
          continue;
        }

        if (frameType is "EOSE" or "CLOSED")
        {
          return null;
        }

        if (frameType == "EVENT" && jsonDocument.RootElement.GetArrayLength() >= 3)
        {
          var nostrEvent = NostrEvent.TryRead(jsonDocument.RootElement[2]);
          if (nostrEvent?.Kind == InfoKind
            && string.Equals(nostrEvent.PubKey, nwcConnection.WalletPubkey, StringComparison.Ordinal)
            && nostrEvent.IsValid())
          {
            await TrySendAsync(nostrRelaySession, new JsonArray("CLOSE", subscriptionId).ToJsonString()).ConfigureAwait(false);
            return nostrEvent;
          }
        }
      }
    }
  }

  private async Task<JsonElement> RequestAsync(
    INostrRelaySession nostrRelaySession,
    NwcConnection nwcConnection,
    string method,
    JsonObject parametersJsonObject,
    NwcEncryption nwcEncryption,
    CancellationToken cancellationToken)
  {
    string plaintext = new JsonObject { ["method"] = method, ["params"] = parametersJsonObject.DeepClone() }.ToJsonString();
    byte[] walletPubkey = Convert.FromHexString(nwcConnection.WalletPubkey);
    List<IReadOnlyList<string>> tags = [["p", nwcConnection.WalletPubkey]];
    string content;
    if (nwcEncryption == NwcEncryption.Nip44V2)
    {
      byte[] conversationKey = Nip44Cipher.GetConversationKey(nwcConnection.Secret, walletPubkey);
      content = Nip44Cipher.Encrypt(conversationKey, plaintext);
      CryptographicOperations.ZeroMemory(conversationKey);
      tags.Add(["encryption", Nip44V2Tag]);
    }
    else
    {
      content = Nip04Cipher.Encrypt(nwcConnection.Secret, walletPubkey, plaintext);
    }

    var requestNostrEvent = NostrEvent.Create(nwcConnection.Secret, TimeProvider.GetUtcNow().ToUnixTimeSeconds(), RequestKind, tags, content);
    string subscriptionId = "nwc-" + Guid.NewGuid().ToString("N");
    JsonObject filterJsonObject = new()
    {
      ["kinds"] = new JsonArray(ResponseKind),
      ["authors"] = new JsonArray(nwcConnection.WalletPubkey),
      ["#e"] = new JsonArray(requestNostrEvent.Id),
    };
    await nostrRelaySession.SendAsync(new JsonArray("REQ", subscriptionId, filterJsonObject).ToJsonString(), cancellationToken).ConfigureAwait(false);
    await nostrRelaySession.SendAsync(new JsonArray("EVENT", requestNostrEvent.ToJsonObject()).ToJsonString(), cancellationToken).ConfigureAwait(false);
    try
    {
      while (true)
      {
        string? message = await nostrRelaySession.ReceiveAsync(cancellationToken).ConfigureAwait(false)
          ?? throw new NwcException(NwcException.RelayUnavailable, "The NWC relay closed before the wallet answered.", fromWallet: false);
        using JsonDocument? jsonDocument = TryParse(message);
        if (jsonDocument is null || !TryReadFrame(jsonDocument.RootElement, out string? frameType, out string? frameId))
        {
          continue;
        }

        JsonElement frame = jsonDocument.RootElement;
        if (frameType == "OK"
          && string.Equals(frameId, requestNostrEvent.Id, StringComparison.Ordinal)
          && frame.GetArrayLength() >= 3
          && frame[2].ValueKind == JsonValueKind.False)
        {
          throw new NwcException(NwcException.RelayUnavailable, "The NWC relay rejected the request event.", fromWallet: false);
        }

        if (frameType == "CLOSED" && string.Equals(frameId, subscriptionId, StringComparison.Ordinal))
        {
          throw new NwcException(NwcException.RelayUnavailable, "The NWC relay closed the response subscription.", fromWallet: false);
        }

        if (frameType != "EVENT" || !string.Equals(frameId, subscriptionId, StringComparison.Ordinal) || frame.GetArrayLength() < 3)
        {
          continue;
        }

        JsonElement? result = ReadResponse(NostrEvent.TryRead(frame[2]), nwcConnection, walletPubkey, requestNostrEvent.Id, nwcEncryption);
        if (result is not null)
        {
          return result.Value;
        }
      }
    }
    finally
    {
      await TrySendAsync(nostrRelaySession, new JsonArray("CLOSE", subscriptionId).ToJsonString()).ConfigureAwait(false);
    }
  }

  private static JsonElement? ReadResponse(NostrEvent? responseNostrEvent, NwcConnection nwcConnection, byte[] walletPubkey, string requestId, NwcEncryption nwcEncryption)
  {
    if (responseNostrEvent is null
      || responseNostrEvent.Kind != ResponseKind
      || !string.Equals(responseNostrEvent.PubKey, nwcConnection.WalletPubkey, StringComparison.Ordinal)
      || !string.Equals(responseNostrEvent.FirstTagValue("e"), requestId, StringComparison.Ordinal)
      || !responseNostrEvent.IsValid())
    {
      return null;
    }

    string? plaintext = Decrypt(nwcConnection, walletPubkey, responseNostrEvent.Content, nwcEncryption)
      ?? Decrypt(nwcConnection, walletPubkey, responseNostrEvent.Content, nwcEncryption == NwcEncryption.Nip04 ? NwcEncryption.Nip44V2 : NwcEncryption.Nip04)
      ?? throw new NwcException(NwcException.InvalidResponse, "The NWC response did not decrypt.", fromWallet: false);
    using JsonDocument jsonDocument = TryParse(plaintext)
      ?? throw new NwcException(NwcException.InvalidResponse, "The NWC response is not JSON.", fromWallet: false);
    JsonElement responseJsonElement = jsonDocument.RootElement;
    if (responseJsonElement.ValueKind != JsonValueKind.Object)
    {
      throw new NwcException(NwcException.InvalidResponse, "The NWC response is not a JSON object.", fromWallet: false);
    }

    if (responseJsonElement.TryGetProperty("error", out JsonElement errorJsonElement) && errorJsonElement.ValueKind == JsonValueKind.Object)
    {
      string code = ReadString(errorJsonElement, "code") ?? "OTHER";
      string message = ReadString(errorJsonElement, "message") ?? "NWC error";
      throw new NwcException(code, "NWC wallet error " + code + ": " + message, fromWallet: true);
    }

    if (!responseJsonElement.TryGetProperty("result", out JsonElement resultJsonElement) || resultJsonElement.ValueKind != JsonValueKind.Object)
    {
      throw new NwcException(NwcException.InvalidResponse, "The NWC response has no result.", fromWallet: false);
    }

    return resultJsonElement.Clone();
  }

  private static string? Decrypt(NwcConnection nwcConnection, byte[] walletPubkey, string content, NwcEncryption nwcEncryption)
  {
    if (nwcEncryption == NwcEncryption.Nip04)
    {
      return Nip04Cipher.Decrypt(nwcConnection.Secret, walletPubkey, content);
    }

    byte[] conversationKey = Nip44Cipher.GetConversationKey(nwcConnection.Secret, walletPubkey);
    try
    {
      return Nip44Cipher.Decrypt(conversationKey, content);
    }
    finally
    {
      CryptographicOperations.ZeroMemory(conversationKey);
    }
  }

  private static async Task TrySendAsync(INostrRelaySession nostrRelaySession, string message)
  {
    try
    {
      using CancellationTokenSource cancellationTokenSource = new(TimeSpan.FromSeconds(1));
      await nostrRelaySession.SendAsync(message, cancellationTokenSource.Token).ConfigureAwait(false);
    }
    catch (WebSocketException)
    {
    }
    catch (IOException)
    {
    }
    catch (OperationCanceledException)
    {
    }
    catch (ObjectDisposedException)
    {
    }
    catch (InvalidOperationException)
    {
    }
  }

  private static bool TryReadFrame(JsonElement frame, [NotNullWhen(true)] out string? frameType, out string? second)
  {
    frameType = null;
    second = null;
    if (frame.ValueKind != JsonValueKind.Array || frame.GetArrayLength() < 2 || frame[0].ValueKind != JsonValueKind.String)
    {
      return false;
    }

    frameType = frame[0].GetString()!;
    second = frame[1].ValueKind == JsonValueKind.String ? frame[1].GetString() : null;
    return true;
  }

  private static JsonDocument? TryParse(string message)
  {
    try
    {
      return JsonDocument.Parse(message);
    }
    catch (JsonException)
    {
      return null;
    }
  }

  private static string? ReadString(JsonElement jsonElement, string name) =>
    jsonElement.TryGetProperty(name, out JsonElement valueJsonElement) && valueJsonElement.ValueKind == JsonValueKind.String
      ? valueJsonElement.GetString()
      : null;

  private static long? ReadInt64(JsonElement jsonElement, string name) =>
    jsonElement.TryGetProperty(name, out JsonElement valueJsonElement) && valueJsonElement.ValueKind == JsonValueKind.Number && valueJsonElement.TryGetInt64(out long value)
      ? value
      : null;

  private static DateTimeOffset? ReadUnixTime(JsonElement jsonElement, string name)
  {
    long? seconds = ReadInt64(jsonElement, name);
    return seconds is > 0 and < 253402300800 ? DateTimeOffset.FromUnixTimeSeconds(seconds.Value) : null;
  }
}
