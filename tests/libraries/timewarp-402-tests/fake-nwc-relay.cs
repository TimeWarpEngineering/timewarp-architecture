#region Purpose
// CI-safe Nostr relay plus Alby-Hub-like NWC wallet behind INostrRelayConnector: answers info queries and make_invoice / lookup_invoice requests with signed, encrypted replies.
#endregion

#region Design
// Speaks NIP-01 frames exactly as a relay would, so NwcClient runs its real code path: the wallet
// checks the request signature, decrypts with its own secret (NIP-04 or NIP-44 v2, per the
// request's encryption tag), and replies with kind 23195 tagged p = client and e = request id,
// encrypted with the same scheme and signed by the wallet key. make_invoice draws a random
// preimage, encodes a BOLT11 for the requested amount and expiry, and remembers the preimage so a
// test can pay the invoice (Preimages). RequestConcurrentQueue records what each relay received. Knobs: AdvertisedEncryption (null = no info event),
// AcceptedEncryptions (others get UNSUPPORTED_ENCRYPTION, encrypted with NIP-04), DownRelays
// (connect throws), SilentRelays (connect works, nothing is ever answered), ErrorCode (every
// request gets that wallet error), CurrencyPrefix and AmountOverrideMsats (a wallet that issues a
// mismatching invoice), and ForgeResponses (replies signed by another key, which must be ignored).
#endregion

namespace TimeWarp.X402.TestSupport;

internal sealed class FakeNwcRelay : INostrRelayConnector
{
  public const string WalletSecretHex = "1111111111111111111111111111111111111111111111111111111111111111";

  public const string ClientSecretHex = "2222222222222222222222222222222222222222222222222222222222222222";

  private static readonly byte[] WalletSecret = Convert.FromHexString(WalletSecretHex);

  private static readonly byte[] ForgerSecret = Convert.FromHexString("3333333333333333333333333333333333333333333333333333333333333333");

  public FakeNwcRelay(TimeProvider timeProvider)
  {
    TimeProvider = timeProvider;
  }

  public static string WalletPubkey { get; } = NostrKeys.GetPublicKeyHex(WalletSecret);

  public TimeProvider TimeProvider { get; }

  public string? AdvertisedEncryption { get; set; } = "nip44_v2 nip04";

  public HashSet<NwcEncryption> AcceptedEncryptions { get; } = [NwcEncryption.Nip04, NwcEncryption.Nip44V2];

  public HashSet<string> DownRelays { get; } = new(StringComparer.Ordinal);

  public HashSet<string> SilentRelays { get; } = new(StringComparer.Ordinal);

  public string? ErrorCode { get; set; }

  public string CurrencyPrefix { get; set; } = "bc";

  public long? AmountOverrideMsats { get; set; }

  public bool ForgeResponses { get; set; }

  public ConcurrentDictionary<string, string> Preimages { get; } = new(StringComparer.Ordinal);

  public ConcurrentQueue<(string Relay, string Method, NwcEncryption NwcEncryption, JsonObject ParamsJsonObject)> RequestConcurrentQueue { get; } = new();

  public ConcurrentQueue<string> ConnectionConcurrentQueue { get; } = new();

  public static string ConnectionString(params string[] relays) =>
    "nostr+walletconnect://" + WalletPubkey + "?"
    + string.Concat(relays.Select(static relay => "relay=" + Uri.EscapeDataString(relay) + "&"))
    + "secret=" + ClientSecretHex;

  public Task<INostrRelaySession> ConnectAsync(Uri relayUri, CancellationToken cancellationToken = default)
  {
    string relay = relayUri.OriginalString;
    ConnectionConcurrentQueue.Enqueue(relay);
    if (DownRelays.Contains(relay))
    {
      throw new WebSocketException("simulated relay down");
    }

    return Task.FromResult<INostrRelaySession>(new Session(this, relay, SilentRelays.Contains(relay)));
  }

  private sealed class Session : INostrRelaySession
  {
    private readonly FakeNwcRelay FakeNwcRelay;
    private readonly string Relay;
    private readonly bool Silent;
    private readonly Channel<string> OutboxChannel = Channel.CreateUnbounded<string>();
    private readonly Dictionary<string, string> ResponseSubscriptions = new(StringComparer.Ordinal);

    public Session(FakeNwcRelay fakeNwcRelay, string relay, bool silent)
    {
      FakeNwcRelay = fakeNwcRelay;
      Relay = relay;
      Silent = silent;
    }

    public Task SendAsync(string message, CancellationToken cancellationToken = default)
    {
      if (Silent)
      {
        return Task.CompletedTask;
      }

      using var jsonDocument = JsonDocument.Parse(message);
      JsonElement frame = jsonDocument.RootElement;
      string frameType = frame[0].GetString()!;
      if (frameType == "REQ")
      {
        string subscriptionId = frame[1].GetString()!;
        JsonElement filter = frame[2];
        int kind = filter.GetProperty("kinds")[0].GetInt32();
        if (kind == NwcClient.InfoKind)
        {
          if (FakeNwcRelay.AdvertisedEncryption is not null)
          {
            List<IReadOnlyList<string>> tags = [["encryption", FakeNwcRelay.AdvertisedEncryption]];
            var infoNostrEvent = NostrEvent.Create(WalletSecret, Now(), NwcClient.InfoKind, tags, "pay_invoice make_invoice lookup_invoice");
            OutboxChannel.Writer.TryWrite(new JsonArray("EVENT", subscriptionId, infoNostrEvent.ToJsonObject()).ToJsonString());
          }

          OutboxChannel.Writer.TryWrite(new JsonArray("EOSE", subscriptionId).ToJsonString());
        }
        else
        {
          ResponseSubscriptions[filter.GetProperty("#e")[0].GetString()!] = subscriptionId;
        }
      }
      else if (frameType == "EVENT")
      {
        Handle(NostrEvent.TryRead(frame[1])!);
      }

      return Task.CompletedTask;
    }

    public async Task<string?> ReceiveAsync(CancellationToken cancellationToken = default) =>
      await OutboxChannel.Reader.ReadAsync(cancellationToken).ConfigureAwait(false);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private void Handle(NostrEvent requestNostrEvent)
    {
      requestNostrEvent.IsValid().ShouldBeTrue();
      requestNostrEvent.Kind.ShouldBe(NwcClient.RequestKind);
      requestNostrEvent.FirstTagValue("p").ShouldBe(WalletPubkey);
      OutboxChannel.Writer.TryWrite(new JsonArray("OK", requestNostrEvent.Id, true, "").ToJsonString());
      NwcEncryption nwcEncryption = requestNostrEvent.FirstTagValue("encryption") == NwcClient.Nip44V2Tag ? NwcEncryption.Nip44V2 : NwcEncryption.Nip04;
      byte[] clientPubkey = Convert.FromHexString(requestNostrEvent.PubKey);
      JsonObject responseJsonObject;
      NwcEncryption responseNwcEncryption = nwcEncryption;
      if (!FakeNwcRelay.AcceptedEncryptions.Contains(nwcEncryption))
      {
        responseJsonObject = Error("UNSUPPORTED_ENCRYPTION", "encryption not supported");
        responseNwcEncryption = NwcEncryption.Nip04;
        FakeNwcRelay.RequestConcurrentQueue.Enqueue((Relay, "?", nwcEncryption, new JsonObject()));
      }
      else
      {
        string plaintext = nwcEncryption == NwcEncryption.Nip44V2
          ? Nip44Cipher.Decrypt(Nip44Cipher.GetConversationKey(WalletSecret, clientPubkey), requestNostrEvent.Content)!
          : Nip04Cipher.Decrypt(WalletSecret, clientPubkey, requestNostrEvent.Content)!;
        JsonObject requestJsonObject = JsonNode.Parse(plaintext)!.AsObject();
        string method = requestJsonObject["method"]!.GetValue<string>();
        JsonObject paramsJsonObject = requestJsonObject["params"]!.AsObject();
        FakeNwcRelay.RequestConcurrentQueue.Enqueue((Relay, method, nwcEncryption, (JsonObject)paramsJsonObject.DeepClone()));
        responseJsonObject = FakeNwcRelay.ErrorCode is not null
          ? Error(FakeNwcRelay.ErrorCode, "simulated wallet error")
          : method == "make_invoice" ? MakeInvoice(paramsJsonObject)
          : LookupInvoice(paramsJsonObject);
      }

      string content = responseNwcEncryption == NwcEncryption.Nip44V2
        ? Nip44Cipher.Encrypt(Nip44Cipher.GetConversationKey(WalletSecret, clientPubkey), responseJsonObject.ToJsonString())
        : Nip04Cipher.Encrypt(WalletSecret, clientPubkey, responseJsonObject.ToJsonString());
      List<IReadOnlyList<string>> tags = [["p", requestNostrEvent.PubKey], ["e", requestNostrEvent.Id]];
      var responseNostrEvent = NostrEvent.Create(FakeNwcRelay.ForgeResponses ? ForgerSecret : WalletSecret, Now(), NwcClient.ResponseKind, tags, content);
      if (FakeNwcRelay.ForgeResponses)
      {
        responseNostrEvent = responseNostrEvent with { PubKey = WalletPubkey };
      }

      OutboxChannel.Writer.TryWrite(new JsonArray("EVENT", ResponseSubscriptions[requestNostrEvent.Id], responseNostrEvent.ToJsonObject()).ToJsonString());
    }

    private JsonObject MakeInvoice(JsonObject paramsJsonObject)
    {
      long amountMsats = FakeNwcRelay.AmountOverrideMsats ?? paramsJsonObject["amount"]!.GetValue<long>();
      long expirySeconds = paramsJsonObject["expiry"]!.GetValue<long>();
      byte[] preimage = RandomNumberGenerator.GetBytes(32);
      byte[] paymentHash = SHA256.HashData(preimage);
      DateTimeOffset createdAt = FakeNwcRelay.TimeProvider.GetUtcNow();
      string invoice = Bolt11TestEncoder.Encode(FakeNwcRelay.CurrencyPrefix, amountMsats, paymentHash, createdAt, TimeSpan.FromSeconds(expirySeconds));
      string paymentHashHex = Convert.ToHexStringLower(paymentHash);
      FakeNwcRelay.Preimages[paymentHashHex] = Convert.ToHexStringLower(preimage);
      return new JsonObject
      {
        ["result_type"] = "make_invoice",
        ["result"] = new JsonObject
        {
          ["type"] = "incoming",
          ["invoice"] = invoice,
          ["payment_hash"] = paymentHashHex,
          ["amount"] = amountMsats,
          ["created_at"] = createdAt.ToUnixTimeSeconds(),
          ["expires_at"] = createdAt.ToUnixTimeSeconds() + expirySeconds,
        },
      };
    }

    private JsonObject LookupInvoice(JsonObject paramsJsonObject)
    {
      string paymentHash = paramsJsonObject["payment_hash"]!.GetValue<string>();
      return new JsonObject
      {
        ["result_type"] = "lookup_invoice",
        ["result"] = new JsonObject
        {
          ["type"] = "incoming",
          ["payment_hash"] = paymentHash,
          ["amount"] = 1000,
          ["state"] = "settled",
          ["settled_at"] = Now(),
          ["preimage"] = FakeNwcRelay.Preimages.GetValueOrDefault(paymentHash),
        },
      };
    }

    private static JsonObject Error(string code, string message) =>
      new()
      {
        ["result_type"] = "make_invoice",
        ["error"] = new JsonObject { ["code"] = code, ["message"] = message },
      };

    private long Now() => FakeNwcRelay.TimeProvider.GetUtcNow().ToUnixTimeSeconds();
  }
}
