#region Purpose
// End-to-end tests for the agent public-key registration ceremony (StartAgentKeyRegistration +
// CompleteAgentKeyRegistration): real host, a deterministic-shape (per-instance-random) software
// agent key standing in for a real agent SDK.
#endregion

#region Design
// Unlike the passkey suites, these tests use WebTestServerApplication.GetResponse
// throughout — no cookie/session is issued by this ceremony (agents get bearer tokens, not browser
// sessions; see CompleteAgentKeyRegistration.Handler's Design region), so there is nothing here that
// requires the real-HTTP-vs-ScopedSender distinction those suites needed.
// WebTestServerApplication (and its in-memory IPrincipalStore singleton) is shared across every test
// method in this class (one SetupOnce host per class — see IntegrationSoftwareAgentKey's Design
// region) — each test that registers a key uses ITS OWN IntegrationSoftwareAgentKey instance, so
// KeyIds never collide across test methods.
#endregion

namespace AgentRegistration_;

using StartAgentKeyRegistration = TimeWarp.Architecture.Features.Identity.StartAgentKeyRegistration;
using CompleteAgentKeyRegistration = TimeWarp.Architecture.Features.Identity.CompleteAgentKeyRegistration;

internal class Returns_
{

  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Returns_>();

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

  public static async Task Ok_With_PrincipalId_And_KeyId_Given_Valid_Registration()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    CompleteAgentKeyRegistration.Command completeCommand = await BuildValidCompleteCommand(integrationSoftwareAgentKey);

    OneOf<CompleteAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompleteAgentKeyRegistration.Response>(completeCommand, CancellationToken.None);

    result.IsT0.ShouldBeTrue("Registration should succeed.");
    result.AsT0.PrincipalId.IsEmpty.ShouldBeFalse();
    IPrincipalStore principalStore = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IPrincipalStore>();
    (await principalStore.GetPrincipalAsync(result.AsT0.PrincipalId)).ShouldNotBeNull().DisplayName.ShouldBe("Build bot");
    result.AsT0.KeyId.ShouldBe(Base64Url.EncodeToString(integrationSoftwareAgentKey.KeyId));
  }

  public static async Task BadRequest_Given_Reused_Challenge()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    CompleteAgentKeyRegistration.Command completeCommand = await BuildValidCompleteCommand(integrationSoftwareAgentKey);

    OneOf<CompleteAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> first =
      await WebTestServerApplication.GetResponse<CompleteAgentKeyRegistration.Response>(completeCommand, CancellationToken.None);
    first.IsT0.ShouldBeTrue("First completion should succeed.");

    OneOf<CompleteAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> replay =
      await WebTestServerApplication.GetResponse<CompleteAgentKeyRegistration.Response>(completeCommand, CancellationToken.None);

    replay.IsT2.ShouldBeTrue("Replayed completion should fail.");
    replay.AsT2.Status.ShouldBe(400);
  }

  public static async Task BadRequest_Given_Tampered_Signature()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();

    OneOf<StartAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> start =
      await WebTestServerApplication.GetResponse<StartAgentKeyRegistration.Response>(new StartAgentKeyRegistration.Command(), CancellationToken.None);
    byte[] challenge = Base64Url.DecodeFromChars(start.AsT0.Challenge);
    byte[] signature = integrationSoftwareAgentKey.Sign(AgentKeyCeremonyType.Registration, challenge);
    signature[0] ^= 0xFF;

    var completeCommand = new CompleteAgentKeyRegistration.Command
    {
      PublicKey = Base64Url.EncodeToString(integrationSoftwareAgentKey.SpkiPublicKey),
      Challenge = Base64Url.EncodeToString(challenge),
      Signature = Base64Url.EncodeToString(signature)
    };

    OneOf<CompleteAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompleteAgentKeyRegistration.Response>(completeCommand, CancellationToken.None);

    result.IsT2.ShouldBeTrue("Tampered-signature completion should fail.");
    result.AsT2.Status.ShouldBe(400);
  }

  public static async Task BadRequest_Given_Malformed_Public_Key()
  {
    OneOf<StartAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> start =
      await WebTestServerApplication.GetResponse<StartAgentKeyRegistration.Response>(new StartAgentKeyRegistration.Command(), CancellationToken.None);
    byte[] challenge = Base64Url.DecodeFromChars(start.AsT0.Challenge);

    var completeCommand = new CompleteAgentKeyRegistration.Command
    {
      PublicKey = Base64Url.EncodeToString([0xFF, 0xFF, 0xFF, 0x00, 0x01]),
      Challenge = Base64Url.EncodeToString(challenge),
      Signature = Base64Url.EncodeToString([1, 2, 3])
    };

    OneOf<CompleteAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> result =
      await WebTestServerApplication.GetResponse<CompleteAgentKeyRegistration.Response>(completeCommand, CancellationToken.None);

    result.IsT2.ShouldBeTrue("Malformed-public-key completion should fail.");
    result.AsT2.Status.ShouldBe(400);
  }

  public static async Task Conflict_Given_Duplicate_Key()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();

    CompleteAgentKeyRegistration.Command firstCommand = await BuildValidCompleteCommand(integrationSoftwareAgentKey);
    OneOf<CompleteAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> first =
      await WebTestServerApplication.GetResponse<CompleteAgentKeyRegistration.Response>(firstCommand, CancellationToken.None);
    first.IsT0.ShouldBeTrue("First registration should succeed.");

    CompleteAgentKeyRegistration.Command secondCommand = await BuildValidCompleteCommand(integrationSoftwareAgentKey);
    OneOf<CompleteAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> second =
      await WebTestServerApplication.GetResponse<CompleteAgentKeyRegistration.Response>(secondCommand, CancellationToken.None);

    second.IsT2.ShouldBeTrue("Duplicate key registration should fail.");
    second.AsT2.Status.ShouldBe(409);
  }

  public static async Task ValidationError_Given_Oversized_PublicKey()
  {
    var command = new CompleteAgentKeyRegistration.Command
    {
      PublicKey = new string('A', (2 * 1024) + 1),
      Challenge = "QQ",
      Signature = "QQ"
    };

    await WebTestServerApplication.ConfirmEndpointValidationError<CompleteAgentKeyRegistration.Response>
      (command, nameof(CompleteAgentKeyRegistration.Command.PublicKey));
  }

  public static async Task ValidationError_Given_Oversized_Nickname()
  {
    var command = new CompleteAgentKeyRegistration.Command
    {
      PublicKey = "QQ",
      Challenge = "QQ",
      Signature = "QQ",
      Nickname = new string('A', 65)
    };

    await WebTestServerApplication.ConfirmEndpointValidationError<CompleteAgentKeyRegistration.Response>
      (command, nameof(CompleteAgentKeyRegistration.Command.Nickname));
  }

  private static async Task<CompleteAgentKeyRegistration.Command> BuildValidCompleteCommand(IntegrationSoftwareAgentKey integrationSoftwareAgentKey)
  {
    OneOf<StartAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> start =
      await WebTestServerApplication.GetResponse<StartAgentKeyRegistration.Response>(new StartAgentKeyRegistration.Command(), CancellationToken.None);

    byte[] challenge = Base64Url.DecodeFromChars(start.AsT0.Challenge);
    byte[] signature = integrationSoftwareAgentKey.Sign(AgentKeyCeremonyType.Registration, challenge);

    return new CompleteAgentKeyRegistration.Command
    {
      Nickname = "Build bot",
      PublicKey = Base64Url.EncodeToString(integrationSoftwareAgentKey.SpkiPublicKey),
      Challenge = Base64Url.EncodeToString(challenge),
      Signature = Base64Url.EncodeToString(signature)
    };
  }

}
