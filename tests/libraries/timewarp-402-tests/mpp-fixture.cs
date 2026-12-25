#region Purpose
// Builds an MppRail with fakes plus matching options, challenges, credentials, and receipts for MPP tests.
#endregion

#region Design
// Base Sepolia USDC, PayTo 0x...dEaD, price $0.10 (100000 base units at 6 decimals). The clock
// starts at a fixed instant; receipts default to a block mined ten seconds after the challenge
// with one confirmation and one matching Transfer log, so each test changes one fact.
#endregion

namespace TimeWarp.X402.TestSupport;

internal sealed class MppFixture
{
  public const string PayTo = "0x000000000000000000000000000000000000dEaD";

  public static string Payer => TimeWarp.Architecture.Testing.EvmTestWallet.Payer;

  public const string Realm = "api.example.test";

  public const string Amount = "100000";

  public static readonly DateTimeOffset Start = new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

  public MppFixture(IFacilitatorClient? facilitatorClient = null)
  {
    ManualTimeProvider = new ManualTimeProvider(Start);
    FakeEvmReceiptReader = new FakeEvmReceiptReader();
    InMemoryPaymentReferenceStore = new InMemoryPaymentReferenceStore();
    MppRail = new MppRail(
      [new EvmChargeMethod(FakeEvmReceiptReader, facilitatorClient ?? MockFacilitator, ManualTimeProvider)],
      MppChallengeBinder.FromSecret("unit-test-binding-secret"),
      InMemoryPaymentReferenceStore,
      ManualTimeProvider);
  }

  public MockFacilitator MockFacilitator { get; } = new()
  {
    FacilitatorVerifyResult = new() { IsValid = true },
    FacilitatorSettleResult = new() { Success = true, Transaction = Hash(10), Network = "eip155:84532" },
  };

  public ManualTimeProvider ManualTimeProvider { get; }

  public FakeEvmReceiptReader FakeEvmReceiptReader { get; }

  public InMemoryPaymentReferenceStore InMemoryPaymentReferenceStore { get; }

  public MppRail MppRail { get; }

  public static PaymentOptions Options(string price = "$0.10", string resource = "/api/tip", string? credentialHeader = null) =>
    PaymentOptions.CreateTestnetDefaults(PayTo, resource, price) with
    {
      MppOptions = new MppOptions
      {
        Realm = Realm,
        CredentialHeader = credentialHeader,
        Methods =
        [
          new EvmChargeOptions
          {
            RpcUri = new Uri("https://rpc.example.test"),
            ChainId = EvmNetworks.BaseSepoliaChainId,
            Currency = EvmNetworks.BaseSepoliaUsdc,
          },
        ],
      },
    };

  public static string Hash(int number) => "0x" + number.ToString("x64", CultureInfo.InvariantCulture);

  public static string Credential(MppChallenge mppChallenge) => TimeWarp.Architecture.Testing.EvmTestWallet.Credential(mppChallenge);

  public static string Topic(string address) => "0x000000000000000000000000" + address[2..];

  public MppChallenge Challenge(PaymentOptions paymentOptions) => MppRail.BuildChallengesAsync(paymentOptions).GetAwaiter().GetResult().Single();

  public EvmTransactionReceipt Receipt(
    string hash,
    string amount = Amount,
    string recipient = PayTo,
    string token = EvmNetworks.BaseSepoliaUsdc,
    long chainId = EvmNetworks.BaseSepoliaChainId,
    bool succeeded = true,
    long blockNumber = 100,
    long latestBlockNumber = 100,
    TimeSpan? minedAfterStart = null)
  {
    EvmTransactionReceipt evmTransactionReceipt = new()
    {
      TransactionHash = hash,
      ChainId = chainId,
      Succeeded = succeeded,
      BlockNumber = blockNumber,
      LatestBlockNumber = latestBlockNumber,
      BlockTimestamp = Start + (minedAfterStart ?? TimeSpan.FromSeconds(10)),
      From = Payer,
      Logs =
      [
        new EvmLog(
          token,
          [EvmChargeMethod.TransferTopic, Topic(Payer), Topic(recipient)],
          "0x" + BigInteger.Parse(amount, CultureInfo.InvariantCulture).ToString("x64", CultureInfo.InvariantCulture)),
      ],
    };
    MockFacilitator.FacilitatorSettleResult = new() { Success = true, Transaction = hash, Network = "eip155:84532" };
    FakeEvmReceiptReader.Add(evmTransactionReceipt);
    return evmTransactionReceipt;
  }
}
