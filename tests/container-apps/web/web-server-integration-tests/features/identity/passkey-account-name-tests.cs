#region Purpose
// The WebAuthn user name every new passkey carries is
// "TimeWarp account · <account fingerprint>" for the account it will belong to — a pre-allocated
// principal for a new account, the signed-in principal for Settings "Create a passkey".
#endregion

#region Design
// Real HTTP with isolated HttpClients (same rationale as PasskeyRegistration_/CredentialAdd_): the
// shared Web.HttpClient's ambient cookie jar may carry an earlier test's session, so every Start
// here goes through a client this test built — anonymous for the new-account path, carrying only
// its own session cookie for the current-account path.
// "The principal created at Complete has the pre-allocated id" is proven from the outside: the
// fingerprint in the name Start sent equals PrincipalFingerprint of the PrincipalId Complete returns
// (the pre-allocated id is never on the wire, so there is nothing else to compare against — that
// absence is itself pinned at contract level by StartPasskeyRegistration_Command_Should).
// The two refusals mirror each other: a current-account challenge cannot mint a new account
// (Complete → 400, no principal) and a new-account challenge cannot add to the caller's account
// (AddPasskey → 400, no credential) — so a stored name always names the account it belongs to.
// "Unused challenge leaves no principal" counts IPrincipalStore principals around Start calls that
// are never completed; expiry of the same state is pinned in the library's challenge-store tests.
#endregion

namespace PasskeyAccountName_;

using AddPasskey = TimeWarp.Architecture.Features.Identity.AddPasskey;
using StartPasskeyRegistration = TimeWarp.Architecture.Features.Identity.StartPasskeyRegistration;
using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
using GetCurrentSession = TimeWarp.Architecture.Features.Identity.GetCurrentSession;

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

  public static async Task New_Account_Name_Matches_The_Principal_Complete_Mints()
  {
    using HttpClient httpClient = NewClient(sessionCookie: null);

    (string name, string displayName, byte[] challenge) = await StartAsync(httpClient, forCurrentAccount: false);

    name.ShouldStartWith(PasskeyAccountName.Prefix);
    displayName.ShouldBe(name);
    name.ShouldNotContain("TimeWarp user");

    CompletePasskeyRegistration.Response completedResponse = await CompleteAsync(httpClient, challenge, new IntegrationSoftwareAuthenticator());

    name.ShouldBe(PasskeyAccountName.For(completedResponse.PrincipalId));
  }

  public static async Task Two_New_Accounts_Get_Different_Names()
  {
    using HttpClient httpClient = NewClient(sessionCookie: null);

    (string first, _, byte[] firstChallenge) = await StartAsync(httpClient, forCurrentAccount: false);
    (string second, _, byte[] secondChallenge) = await StartAsync(httpClient, forCurrentAccount: false);

    first.ShouldNotBe(second);

    CompletePasskeyRegistration.Response firstAccountResponse = await CompleteAsync(httpClient, firstChallenge, new IntegrationSoftwareAuthenticator());
    CompletePasskeyRegistration.Response secondAccountResponse = await CompleteAsync(httpClient, secondChallenge, new IntegrationSoftwareAuthenticator());

    firstAccountResponse.PrincipalId.ShouldNotBe(secondAccountResponse.PrincipalId);
    first.ShouldBe(PasskeyAccountName.For(firstAccountResponse.PrincipalId));
    second.ShouldBe(PasskeyAccountName.For(secondAccountResponse.PrincipalId));
  }

  public static async Task Signed_In_Add_Uses_The_Callers_Account_Name_Every_Time()
  {
    (PrincipalId principalId, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    using HttpClient httpClient = NewClient(sessionCookie);
    string expected = PasskeyAccountName.For(principalId);

    (string firstName, string firstDisplayName, byte[] firstChallenge) = await StartAsync(httpClient, forCurrentAccount: true);
    firstName.ShouldBe(expected);
    firstDisplayName.ShouldBe(expected);
    await AddPasskeyAsync(httpClient, firstChallenge);

    (string secondName, _, byte[] secondChallenge) = await StartAsync(httpClient, forCurrentAccount: true);
    secondName.ShouldBe(firstName);
    await AddPasskeyAsync(httpClient, secondChallenge);

    GetCurrentSession.Response sessionResponse = await GetSessionAsync(httpClient);
    sessionResponse.AccountFingerprint.ShouldBe(PrincipalFingerprint.Compute(principalId));
    PasskeyAccountName.Format(sessionResponse.AccountFingerprint!).ShouldBe(expected);
  }

  public static async Task Unauthorized_Given_ForCurrentAccount_Without_Session()
  {
    using HttpClient httpClient = NewClient(sessionCookie: null);
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);

    HttpResponseMessage httpResponseMessage = await testApiService.GetHttpResponseMessage
    (
      new StartPasskeyRegistration.Command { ForCurrentAccount = true },
      CancellationToken.None
    );

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task BadRequest_And_No_Principal_Given_Current_Account_Challenge_Used_For_New_Account()
  {
    (PrincipalId _, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    using HttpClient httpClient = NewClient(sessionCookie);
    int before = await CountPrincipalsAsync();

    (_, _, byte[] challenge) = await StartAsync(httpClient, forCurrentAccount: true);
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);
    HttpResponseMessage httpResponseMessage = await testApiService.GetHttpResponseMessage
    (
      BuildCompleteCommand(challenge, new IntegrationSoftwareAuthenticator()),
      CancellationToken.None
    );

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    (await CountPrincipalsAsync()).ShouldBe(before);
  }

  public static async Task BadRequest_And_No_Credential_Given_New_Account_Challenge_Used_For_AddPasskey()
  {
    (PrincipalId principalId, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    using HttpClient httpClient = NewClient(sessionCookie);
    int before = await CountCredentialsAsync(principalId);

    (_, _, byte[] challenge) = await StartAsync(httpClient, forCurrentAccount: false);
    (string credentialId, string clientDataJson, string attestationObject) =
      BuildAttestation(challenge, new IntegrationSoftwareAuthenticator());
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);
    HttpResponseMessage httpResponseMessage = await testApiService.GetHttpResponseMessage
    (
      new AddPasskey.Command
      {
        CredentialId = credentialId,
        ClientDataJson = clientDataJson,
        AttestationObject = attestationObject
      },
      CancellationToken.None
    );

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    (await CountCredentialsAsync(principalId)).ShouldBe(before);
  }

  public static async Task Unused_Challenges_Leave_No_Principal()
  {
    using HttpClient httpClient = NewClient(sessionCookie: null);
    int before = await CountPrincipalsAsync();

    for (int i = 0; i < 3; i++)
    {
      await StartAsync(httpClient, forCurrentAccount: false);
    }

    (await CountPrincipalsAsync()).ShouldBe(before);
  }

  private static HttpClient NewClient(string? sessionCookie)
  {
    HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    if (sessionCookie is not null)
    {
      httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    }

    return httpClient;
  }

  private static async Task<(string Name, string DisplayName, byte[] Challenge)> StartAsync(HttpClient httpClient, bool forCurrentAccount)
  {
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);
    HttpResponseMessage httpResponseMessage = await testApiService.GetHttpResponseMessage
    (
      new StartPasskeyRegistration.Command { ForCurrentAccount = forCurrentAccount },
      CancellationToken.None
    );
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);

    StartPasskeyRegistration.Response? startResponse =
      JsonSerializer.Deserialize<StartPasskeyRegistration.Response>(await httpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    startResponse.ShouldNotBeNull();

    using JsonDocument jsonDocument = JsonDocument.Parse(startResponse.OptionsJson);
    JsonElement root = jsonDocument.RootElement;
    JsonElement user = root.GetProperty("user");
    return
    (
      user.GetProperty("name").GetString()!,
      user.GetProperty("displayName").GetString()!,
      Base64Url.DecodeFromChars(root.GetProperty("challenge").GetString()!)
    );
  }

  private static CompletePasskeyRegistration.Command BuildCompleteCommand(byte[] challenge, IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator)
  {
    (string credentialId, string clientDataJson, string attestationObject) = BuildAttestation(challenge, integrationSoftwareAuthenticator);
    return new CompletePasskeyRegistration.Command
    {
      CredentialId = credentialId,
      ClientDataJson = clientDataJson,
      AttestationObject = attestationObject
    };
  }

  private static async Task<CompletePasskeyRegistration.Response> CompleteAsync
  (
    HttpClient httpClient,
    byte[] challenge,
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator
  )
  {
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);
    HttpResponseMessage httpResponseMessage =
      await testApiService.GetHttpResponseMessage(BuildCompleteCommand(challenge, integrationSoftwareAuthenticator), CancellationToken.None);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);

    CompletePasskeyRegistration.Response? completedResponse =
      JsonSerializer.Deserialize<CompletePasskeyRegistration.Response>(await httpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    completedResponse.ShouldNotBeNull();
    return completedResponse;
  }

  private static async Task AddPasskeyAsync(HttpClient httpClient, byte[] challenge)
  {
    (string credentialId, string clientDataJson, string attestationObject) =
      BuildAttestation(challenge, new IntegrationSoftwareAuthenticator());
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);
    HttpResponseMessage httpResponseMessage = await testApiService.GetHttpResponseMessage
    (
      new AddPasskey.Command
      {
        CredentialId = credentialId,
        ClientDataJson = clientDataJson,
        AttestationObject = attestationObject
      },
      CancellationToken.None
    );

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
  }

  private static (string CredentialId, string ClientDataJson, string AttestationObject) BuildAttestation
  (
    byte[] challenge,
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator
  )
  {
    string origin = WebTestServerApplication.HttpClient.BaseAddress!.GetLeftPart(UriPartial.Authority);
    byte[] authenticatorData = integrationSoftwareAuthenticator.BuildAuthenticatorData("localhost", includeAttestedCredentialData: true);
    byte[] attestationObject = IntegrationSoftwareAuthenticator.BuildAttestationObject(authenticatorData);
    byte[] clientDataJson = IntegrationSoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, origin);

    return
    (
      Base64Url.EncodeToString(integrationSoftwareAuthenticator.CredentialId),
      Base64Url.EncodeToString(clientDataJson),
      Base64Url.EncodeToString(attestationObject)
    );
  }

  private static async Task<GetCurrentSession.Response> GetSessionAsync(HttpClient httpClient)
  {
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(GetCurrentSession.Query.RouteTemplate);
    return JsonSerializer.Deserialize<GetCurrentSession.Response>(await httpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetCurrentSession response deserialized to null.");
  }

  private static async Task<int> CountCredentialsAsync(PrincipalId principalId)
  {
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalStore principalStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalStore>();
    return (await principalStore.ListCredentialsAsync(principalId)).Count;
  }

  private static async Task<int> CountPrincipalsAsync()
  {
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalStore principalStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalStore>();
    return (await principalStore.ListPrincipalsAsync()).Count;
  }
}
