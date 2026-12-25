#region Purpose
// Mpp:ChallengeSecret is required outside Development when a payment surface turns MPP on, is at least 32 bytes when set, and the web-server registration fails startup on either.
#endregion

#region Design
// Task 608. Host-free checks of MppChallengeOptionsStartupValidator, plus a wiring check that runs
// WebServerPaymentServices.ConfigureServices on a bare ServiceCollection and calls the options
// startup validator the host runs before it serves (ValidateOnStart). They sit in this suite so
// the file needs no co-located runfile NoWarn preamble. No message may echo the secret.
#endregion

namespace MppChallengeSecret_;

file sealed class FakeHostEnvironment(string environmentName) : IHostEnvironment
{
  public string EnvironmentName { get; set; } = environmentName;

  public string ApplicationName { get; set; } = "web-server";

  public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

  public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}

internal class MppChallengeSecret_Given_
{
  private const string ShortSecret = "0123456789abcdef0123456789abcde";

  private const string LongSecret = "0123456789abcdef0123456789abcdef";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<MppChallengeSecret_Given_>();

  public static Task Missing_Secret_Fails_Outside_Development_Only_When_Mpp_Is_On()
  {
    MppChallengeOptions noSecretMppChallengeOptions = new();
    MppChallengeOptionsStartupValidator.Check(noSecretMppChallengeOptions, isDevelopment: false, mppEnabled: true)
      .ShouldBe(MppChallengeOptionsStartupValidator.MissingSecretMessage);
    MppChallengeOptionsStartupValidator.MissingSecretMessage.ShouldContain("Mpp:ChallengeSecret");
    MppChallengeOptionsStartupValidator.MissingSecretMessage.ShouldContain("Mpp__ChallengeSecret");
    MppChallengeOptionsStartupValidator.Check(noSecretMppChallengeOptions, isDevelopment: false, mppEnabled: false).ShouldBeNull();
    MppChallengeOptionsStartupValidator.Check(noSecretMppChallengeOptions, isDevelopment: true, mppEnabled: true).ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Short_Secret_Fails_In_Every_Environment_Without_Echoing_It()
  {
    MppChallengeOptions shortSecretMppChallengeOptions = new() { ChallengeSecret = ShortSecret };
    System.Text.Encoding.UTF8.GetByteCount(ShortSecret).ShouldBe(31);
    foreach (bool isDevelopment in new[] { true, false })
    {
      string? failure = MppChallengeOptionsStartupValidator.Check(shortSecretMppChallengeOptions, isDevelopment, mppEnabled: true);
      failure.ShouldBe(MppChallengeOptionsStartupValidator.ShortSecretMessage);
      failure!.ShouldNotContain(ShortSecret);
    }

    MppChallengeOptionsStartupValidator.Check(new MppChallengeOptions { ChallengeSecret = LongSecret }, isDevelopment: false, mppEnabled: true)
      .ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Lightning_Alone_Turns_Mpp_On()
  {
    MppChallengeOptionsStartupValidator.AnySurfaceEnabled(new MppSettings(), new MppSettings()).ShouldBeFalse();
    MppChallengeOptionsStartupValidator.AnySurfaceEnabled(
      new MppSettings(),
      new MppSettings
      {
        LightningSettings = new LightningSettings
        {
          NwcConnection = "nostr+walletconnect://79be667ef9dcbbac55a06295ce870b07029bfcdb2dce28d959f2815b16f81798?relay=wss%3A%2F%2Frelay.example.test&secret=2222222222222222222222222222222222222222222222222222222222222222"
        }
      }).ShouldBeTrue();
    MppChallengeOptionsStartupValidator.AnySurfaceEnabled(new MppSettings { RpcUri = new Uri("https://rpc.example.test") }).ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task Shared_Secret_Binds_A_Challenge_Every_Replica_Verifies()
  {
    MppChallenge mppChallenge = new MppChallengeOptions { ChallengeSecret = LongSecret }.CreateBinder().Bind(new MppChallenge
    {
      Id = "",
      Realm = "replica.example",
      Method = "evm",
      Intent = "charge",
      Request = "eyJhbW91bnQiOiIxIn0",
      Expires = "2026-12-13T12:05:00Z"
    });

    new MppChallengeOptions { ChallengeSecret = LongSecret }.CreateBinder().IsBound(mppChallenge).ShouldBeTrue();
    new MppChallengeOptions().CreateBinder().IsBound(mppChallenge).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static async Task Production_Host_With_Mpp_And_No_Secret_Fails_Startup_Validation()
  {
    OptionsValidationException optionsValidationException = await Should.ThrowAsync<OptionsValidationException>(() =>
      ValidateStartupAsync(Environments.Production, secret: null, mppOn: true));
    optionsValidationException.Message.ShouldContain("Mpp:ChallengeSecret");

    OptionsValidationException shortOptionsValidationException = await Should.ThrowAsync<OptionsValidationException>(() =>
      ValidateStartupAsync(Environments.Production, ShortSecret, mppOn: false));
    shortOptionsValidationException.Message.ShouldNotContain(ShortSecret);

    await ValidateStartupAsync(Environments.Production, secret: null, mppOn: false);
    await ValidateStartupAsync(Environments.Development, secret: null, mppOn: true);
    await ValidateStartupAsync(Environments.Production, LongSecret, mppOn: true);
  }

  public static async Task Startup_refuses_mainnet_and_unknown_networks_after_tip_overrides()
  {
    foreach (string network in new[] { "eip155:8453", "eip155:987654321" })
    {
      ServiceCollection serviceCollection = new();
      IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["TipOptions:Network"] = "eip155:84532",
        ["TipOptions:MppSettings:RpcUri"] = "https://rpc.example.test",
        ["TipOptions:MppSettings:TokenAddress"] = EvmNetworks.BaseMainnetUsdc,
      }).Build();
      serviceCollection.AddLogging();
      TimeWarp.Architecture.Web.Server.WebServerSettings.ConfigureServices(serviceCollection, configuration);
      serviceCollection.PostConfigure<TipOptions>(tipOptions =>
        TipEnvironment.ApplyFromEnvironment(tipOptions, name => name == "TIP_NETWORK" ? network : null));
      await using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
      OptionsValidationException optionsValidationException = Should.Throw<OptionsValidationException>(() =>
        _ = serviceProvider.GetRequiredService<IOptions<TipOptions>>().Value);
      optionsValidationException.Message.ShouldContain("TipOptions:MppSettings:RpcUri");
    }
  }

  private static async Task ValidateStartupAsync(string environmentName, string? secret, bool mppOn)
  {
    Dictionary<string, string?> values = [];
    if (secret is not null)
    {
      values[MppChallengeOptions.ChallengeSecretKey] = secret;
    }

    IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    ServiceCollection serviceCollection = new();
    serviceCollection.AddSingleton<IHostEnvironment>(new FakeHostEnvironment(environmentName));
    serviceCollection.AddSingleton(configuration);
    serviceCollection.AddSingleton(System.TimeProvider.System);
    serviceCollection.AddLogging();
    if (mppOn)
    {
      serviceCollection.Configure<MeteredCapabilityOptions>(static meteredCapabilityOptions =>
        meteredCapabilityOptions.MppSettings = new MppSettings { RpcUri = new Uri("https://rpc.example.test") });
    }

    TimeWarp.Architecture.Web.Server.WebServerPaymentServices.ConfigureServices(serviceCollection, configuration);
    await using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    await serviceProvider.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(CancellationToken.None);
  }
}
