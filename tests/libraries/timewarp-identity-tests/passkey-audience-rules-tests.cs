#region Purpose
// PasskeyAudience on SiteSettings and PasskeyAudienceRules: each value on new account, add, sign-in, and save.
#endregion

namespace PasskeyAudienceRules_;

internal class PasskeyAudience_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<PasskeyAudience_Given_>();

  public static Task Create_Should_Default_To_Anyone()
  {
    SiteSettings.Create().PasskeyAudience.ShouldBe(PasskeyAudience.Anyone);
    return Task.CompletedTask;
  }

  public static Task SetPasskeyAudience_Should_Store_And_Reject_Undefined()
  {
    SiteSettings siteSettings = SiteSettings.Create();
    siteSettings.SetPasskeyAudience(PasskeyAudience.AdministratorsOnly);
    siteSettings.PasskeyAudience.ShouldBe(PasskeyAudience.AdministratorsOnly);
    Should.Throw<ArgumentOutOfRangeException>(() => siteSettings.SetPasskeyAudience((PasskeyAudience)7));
    Should.Throw<ArgumentOutOfRangeException>(() => SiteSettings.Create(passkeyAudience: (PasskeyAudience)7));
    siteSettings.PasskeyAudience.ShouldBe(PasskeyAudience.AdministratorsOnly);
    return Task.CompletedTask;
  }

  public static Task ReplacePolicy_Should_Leave_The_Audience()
  {
    SiteSettings siteSettings = SiteSettings.Create(passkeyAudience: PasskeyAudience.ExistingAccounts);
    siteSettings.ReplacePolicy(true, false, PasskeyPromptMode.Required);
    siteSettings.PasskeyAudience.ShouldBe(PasskeyAudience.ExistingAccounts);
    return Task.CompletedTask;
  }

  public static Task NewAccount_Should_Be_Anyone_Only()
  {
    PasskeyAudienceRules.AllowsNewAccount(PasskeyAudience.Anyone).ShouldBeTrue();
    PasskeyAudienceRules.AllowsNewAccount(PasskeyAudience.ExistingAccounts).ShouldBeFalse();
    PasskeyAudienceRules.AllowsNewAccount(PasskeyAudience.AdministratorsOnly).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Add_And_SignIn_Should_Refuse_Only_A_Non_Administrator_Under_AdministratorsOnly()
  {
    foreach (PasskeyAudience passkeyAudience in Enum.GetValues<PasskeyAudience>())
    {
      bool open = passkeyAudience != PasskeyAudience.AdministratorsOnly;
      PasskeyAudienceRules.AllowsAddPasskey(passkeyAudience, isAdministrator: true).ShouldBeTrue();
      PasskeyAudienceRules.AllowsSignIn(passkeyAudience, isAdministrator: true).ShouldBeTrue();
      PasskeyAudienceRules.AllowsAddPasskey(passkeyAudience, isAdministrator: false).ShouldBe(open);
      PasskeyAudienceRules.AllowsSignIn(passkeyAudience, isAdministrator: false).ShouldBe(open);
    }

    return Task.CompletedTask;
  }

  public static Task CanSave_Should_Need_Microsoft365_Only_For_AdministratorsOnly()
  {
    PasskeyAudienceRules.CanSave(PasskeyAudience.Anyone, microsoft365Offered: false).ShouldBeTrue();
    PasskeyAudienceRules.CanSave(PasskeyAudience.ExistingAccounts, microsoft365Offered: false).ShouldBeTrue();
    PasskeyAudienceRules.CanSave(PasskeyAudience.AdministratorsOnly, microsoft365Offered: false).ShouldBeFalse();
    PasskeyAudienceRules.CanSave(PasskeyAudience.AdministratorsOnly, microsoft365Offered: true).ShouldBeTrue();
    return Task.CompletedTask;
  }
}
