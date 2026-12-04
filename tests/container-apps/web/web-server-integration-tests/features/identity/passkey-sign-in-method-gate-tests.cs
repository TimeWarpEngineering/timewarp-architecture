#region Purpose
// Passkey ceremonies return one 403 when Passkey is not listed, and an existing passkey still
// resumes after it is listed again.
#endregion

#region Design
// One host. Registration runs while the checked-in list includes Passkey, which proves the
// ceremony still succeeds with Passkey listed. The live SignInOptions list is then set to both
// methods (start still succeeds), then to Microsoft365 only. Each of the six passkey ceremony
// routes, plus CompleteEntraBootstrapExisting, answers 403 with
// IdentityProblems.SignInMethodDisabledType. The credential row stays.
// Listing Passkey again makes start succeed. The gate reads IOptions, so this mutates the same
// instance the pipeline holds. Agent-key routes are not in the set.
#endregion

namespace PasskeySignInMethodGate_;

using CompleteAddExistingPasskey = TimeWarp.Architecture.Features.Identity.CompleteAddExistingPasskey;
using CompleteEntraBootstrapExisting = TimeWarp.Architecture.Features.Identity.CompleteEntraBootstrapExisting;
using CompletePasskeyAuthentication = TimeWarp.Architecture.Features.Identity.CompletePasskeyAuthentication;
using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
using GetCredentials = TimeWarp.Architecture.Features.Identity.GetCredentials;
using StartAddExistingPasskey = TimeWarp.Architecture.Features.Identity.StartAddExistingPasskey;
using StartPasskeyAuthentication = TimeWarp.Architecture.Features.Identity.StartPasskeyAuthentication;
using StartPasskeyRegistration = TimeWarp.Architecture.Features.Identity.StartPasskeyRegistration;

internal class Returns_
{
  private const string Dummy = "YQ";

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

  public static async Task Refuse_Passkey_Routes_When_Passkey_Is_Not_Listed()
  {
    (_, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

    SetMethods(SignInMethod.Passkey, SignInMethod.Microsoft365);
    HttpResponseMessage bothListedHttpResponseMessage = await PostAsync(StartPasskeyAuthentication.Command.RouteTemplate, new StartPasskeyAuthentication.Command());
    bothListedHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);

    SetMethods(SignInMethod.Microsoft365);
    await ShouldRefuseAsync(StartPasskeyAuthentication.Command.RouteTemplate, new StartPasskeyAuthentication.Command());
    await ShouldRefuseAsync(CompletePasskeyAuthentication.Command.RouteTemplate, new CompletePasskeyAuthentication.Command
    {
      CredentialId = Dummy,
      ClientDataJson = Dummy,
      AuthenticatorData = Dummy,
      Signature = Dummy
    });
    await ShouldRefuseAsync(StartPasskeyRegistration.Command.RouteTemplate, new StartPasskeyRegistration.Command());
    await ShouldRefuseAsync(CompletePasskeyRegistration.Command.RouteTemplate, new CompletePasskeyRegistration.Command
    {
      CredentialId = Dummy,
      ClientDataJson = Dummy,
      AttestationObject = Dummy
    });
    await ShouldRefuseAsync(
      StartAddExistingPasskey.Command.RouteTemplate,
      new StartAddExistingPasskey.Command(),
      sessionCookie);
    await ShouldRefuseAsync(
      CompleteAddExistingPasskey.Command.RouteTemplate,
      new CompleteAddExistingPasskey.Command
      {
        CredentialId = Dummy,
        ClientDataJson = Dummy,
        AuthenticatorData = Dummy,
        Signature = Dummy
      },
      sessionCookie);

    await ShouldRefuseAsync(
      CompleteEntraBootstrapExisting.Command.RouteTemplate,
      new CompleteEntraBootstrapExisting.Command
      {
        CredentialId = Dummy,
        ClientDataJson = Dummy,
        AuthenticatorData = Dummy,
        Signature = Dummy
      });

    using HttpClient listedHttpClient = Client(sessionCookie);
    HttpResponseMessage credentialsHttpResponseMessage = await listedHttpClient.GetAsync(new GetCredentials.Query().GetRouteWithQueryString());
    credentialsHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string credentialsJson = await credentialsHttpResponseMessage.Content.ReadAsStringAsync();
    credentialsJson.ShouldContain("\"credentialType\":\"Passkey\"");
    credentialsJson.ShouldContain("\"isActive\":true");

    SetMethods(SignInMethod.Passkey, SignInMethod.Microsoft365);
    HttpResponseMessage resumedHttpResponseMessage = await PostAsync(StartPasskeyAuthentication.Command.RouteTemplate, new StartPasskeyAuthentication.Command());
    resumedHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
  }

  private static void SetMethods(params SignInMethod[] methods)
  {
    using IServiceScope serviceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateScope();
    SignInOptions signInOptions = serviceScope.ServiceProvider.GetRequiredService<IOptions<SignInOptions>>().Value;
    signInOptions.Methods = [.. methods];
  }

  private static async Task ShouldRefuseAsync<TCommand>(string route, TCommand command, string? sessionCookie = null)
  {
    HttpResponseMessage httpResponseMessage = await PostAsync(route, command, sessionCookie);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    string body = await httpResponseMessage.Content.ReadAsStringAsync();
    body.ShouldContain(IdentityProblems.SignInMethodDisabledType);
    body.ShouldNotContain("\"optionsJson\"");
  }

  private static async Task<HttpResponseMessage> PostAsync<TCommand>(string route, TCommand command, string? sessionCookie = null)
  {
    using HttpClient httpClient = Client(sessionCookie);
    string json = JsonSerializer.Serialize(command, ContractSerializationDefaults.JsonSerializerOptions);
    return await httpClient.PostAsync(route, new StringContent(json, Encoding.UTF8, "application/json"));
  }

  private static HttpClient Client(string? sessionCookie)
  {
    HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    if (sessionCookie is not null)
    {
      httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    }

    return httpClient;
  }
}
