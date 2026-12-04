#region Purpose
// Host-free validator and PublicOrigin helper tests for Authentication:Entra.
#endregion

#region Design
// PublicOrigin is optional. Empty/null stays valid (direct launch). Non-https non-localhost
// values must fail so a proxied http origin cannot reach Entra. TryGetPublicRedirectUri composes
// origin + CallbackPath and ignores trailing slashes on the origin.
#endregion

namespace EntraAuthenticationOptionsValidator_;

internal class Validate_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Validate_Should>();

  public static Task Accept_Empty_Public_Origin()
  {
    EntraAuthenticationOptions entraAuthenticationOptions = EnabledOptions();
    entraAuthenticationOptions.PublicOrigin = "";

    new EntraAuthenticationOptionsValidator().Validate(entraAuthenticationOptions).IsValid.ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task Accept_Https_Public_Origin()
  {
    EntraAuthenticationOptions entraAuthenticationOptions = EnabledOptions();
    entraAuthenticationOptions.PublicOrigin = "https://arch.timewarp.work";

    new EntraAuthenticationOptionsValidator().Validate(entraAuthenticationOptions).IsValid.ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task Accept_Https_Localhost_With_Port()
  {
    EntraAuthenticationOptions entraAuthenticationOptions = EnabledOptions();
    entraAuthenticationOptions.PublicOrigin = "https://localhost:63610";

    new EntraAuthenticationOptionsValidator().Validate(entraAuthenticationOptions).IsValid.ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task Accept_Http_Localhost()
  {
    EntraAuthenticationOptions entraAuthenticationOptions = EnabledOptions();
    entraAuthenticationOptions.PublicOrigin = "http://localhost:63620";

    new EntraAuthenticationOptionsValidator().Validate(entraAuthenticationOptions).IsValid.ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task Reject_Http_Non_Localhost_Public_Origin()
  {
    EntraAuthenticationOptions entraAuthenticationOptions = EnabledOptions();
    entraAuthenticationOptions.PublicOrigin = "http://arch.timewarp.work";

    new EntraAuthenticationOptionsValidator().Validate(entraAuthenticationOptions).IsValid.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Reject_Relative_Public_Origin()
  {
    EntraAuthenticationOptions entraAuthenticationOptions = EnabledOptions();
    entraAuthenticationOptions.PublicOrigin = "arch.timewarp.work";

    new EntraAuthenticationOptionsValidator().Validate(entraAuthenticationOptions).IsValid.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Reject_Public_Origin_With_Path()
  {
    EntraAuthenticationOptions entraAuthenticationOptions = EnabledOptions();
    entraAuthenticationOptions.PublicOrigin = "https://arch.timewarp.work/signin-oidc";

    new EntraAuthenticationOptionsValidator().Validate(entraAuthenticationOptions).IsValid.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Compose_Public_Redirect_Uri_When_Set()
  {
    EntraAuthenticationOptions entraAuthenticationOptions = EnabledOptions();
    entraAuthenticationOptions.PublicOrigin = "https://arch.timewarp.work/";
    entraAuthenticationOptions.CallbackPath = "/signin-oidc";

    entraAuthenticationOptions.TryGetPublicRedirectUri(out string? redirectUri).ShouldBeTrue();
    redirectUri.ShouldBe("https://arch.timewarp.work/signin-oidc");
    return Task.CompletedTask;
  }

  public static Task Skip_Public_Redirect_Uri_When_Unset()
  {
    EntraAuthenticationOptions entraAuthenticationOptions = EnabledOptions();
    entraAuthenticationOptions.PublicOrigin = null;

    entraAuthenticationOptions.TryGetPublicRedirectUri(out string? redirectUri).ShouldBeFalse();
    redirectUri.ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Reject_Obsolete_TrustedTenants_Key()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(
        new Dictionary<string, string?>
        {
          ["Authentication:Entra:TrustedTenants:0"] = "00000000-0000-0000-0000-000000000001"
        })
      .Build();

    FluentValidation.Results.ValidationResult validationResult =
      new EntraAuthenticationOptionsValidator(configuration).Validate(EnabledOptions());
    validationResult.IsValid.ShouldBeFalse();
    validationResult.Errors.ShouldContain(error =>
      error.ErrorMessage == EntraAuthenticationOptionsValidator.TrustedTenantsRemovedMessage);
    return Task.CompletedTask;
  }

  public static Task Reject_Microsoft365_When_ClientId_Is_Empty()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(
        new Dictionary<string, string?>
        {
          ["SignInOptions:Methods:0"] = "Microsoft365"
        })
      .Build();

    EntraAuthenticationOptions entraAuthenticationOptions = new()
    {
      Instance = "https://login.microsoftonline.com/",
      TenantId = "organizations",
      ClientId = "",
      CallbackPath = "/signin-oidc"
    };

    new EntraAuthenticationOptionsValidator(configuration).Validate(entraAuthenticationOptions).IsValid.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Skip_Entra_Fields_When_Microsoft365_Is_Not_Listed()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(
        new Dictionary<string, string?>
        {
          ["SignInOptions:Methods:0"] = "Passkey"
        })
      .Build();

    EntraAuthenticationOptions entraAuthenticationOptions = new() { ClientId = "" };
    new EntraAuthenticationOptionsValidator(configuration).Validate(entraAuthenticationOptions).IsValid.ShouldBeTrue();
    return Task.CompletedTask;
  }

  private static EntraAuthenticationOptions EnabledOptions() =>
    new()
    {
      Instance = "https://login.microsoftonline.com/",
      TenantId = "organizations",
      ClientId = "11111111-1111-1111-1111-111111111111",
      CallbackPath = "/signin-oidc"
    };
}
