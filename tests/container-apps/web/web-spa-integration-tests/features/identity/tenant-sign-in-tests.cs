#region Purpose
// Verify that sign-in actions keep document navigation under the tenant base and challenge the origin API.
#endregion

namespace SignInState_;

internal partial class SignInActions_Should_
{
  public static async Task Keep_The_Tenant_For_Login_And_Passkey_Defaults()
  {
    using SignInSpa signInSpa = new(baseUri: "http://localhost/o/alpha/");
    using SpaTestScope spaTestScope = SpaTestScope.Create(signInSpa);
    signInSpa.ScriptedApiService.Answer<StartPasskeyAuthentication.Command>(_ => new StartPasskeyAuthentication.Response("{}"));
    signInSpa.BrowserFetchScript.Answer<CompletePasskeyAuthentication.Command>(new CompletePasskeyAuthentication.Response(PrincipalId.New()));
    signInSpa.ScriptedApiService.Answer<StartPasskeyRegistration.Command>(_ => new StartPasskeyRegistration.Response("{}"));
    signInSpa.BrowserFetchScript.Answer<CompletePasskeyRegistration.Command>
    (
      new CompletePasskeyRegistration.Response(PrincipalId.New(), CredentialId.New(), "Test Provider")
    );

    await spaTestScope.Send(new SignInState.RedirectToLoginActionSet.Action("/Admin/Roles?tab=2"));
    await spaTestScope.Send(new SignInState.SignInWithPasskeyActionSet.Action(LoginPage.GetSafeReturnUrl(null)));
    await spaTestScope.Send(new SignInState.CreateAccountWithPasskeyActionSet.Action("/"));

    signInSpa.BrowserFetchScript.Sent.ShouldBe
    ([
      ("POST", "http://localhost/api/identity/passkey/authenticate"),
      ("POST", "http://localhost/api/identity/passkey/register")
    ]);
    signInSpa.Navigations(spaTestScope).ShouldBe
    ([
      ("/o/alpha/Login?returnUrl=%2FAdmin%2FRoles%3Ftab%3D2", true),
      ("/o/alpha/", true),
      ("/o/alpha/Settings", true)
    ]);
  }

  public static async Task Send_Only_The_Return_Path_Under_The_Tenant_For_Microsoft365()
  {
    using SignInSpa signInSpa = new(baseUri: "http://localhost/o/alpha/");
    using SpaTestScope spaTestScope = SpaTestScope.Create(signInSpa);

    await spaTestScope.Send(new SignInState.SignInWithMicrosoft365ActionSet.Action("/o/alpha/Admin/Roles"));
    await spaTestScope.Send(new SignInState.SignInWithMicrosoft365ActionSet.Action("/Admin/Roles"));
    await spaTestScope.Send(new CredentialsState.LinkMicrosoft365ActionSet.Action());

    signInSpa.Navigations(spaTestScope).ShouldBe
    ([
      ("/api/identity/entra/challenge?mode=bootstrap&returnUrl=%2Fo%2Falpha%2FAdmin%2FRoles", true),
      ("/api/identity/entra/challenge?mode=bootstrap&returnUrl=%2Fo%2Falpha%2FAdmin%2FRoles", true),
      ("/api/identity/entra/challenge?mode=link&returnUrl=%2Fo%2Falpha%2FSettings", true)
    ]);
  }
}
