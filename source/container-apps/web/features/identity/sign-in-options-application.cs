#region Purpose
// The server-owned list of enabled browser sign-in methods.
#endregion

#region Design
// Section name "SignInOptions" matches the type name: AddFluentValidatedOptions binds by type name.
// Methods is a collection of SignInMethod. The property initializer is both methods, which is the
// template default when the section is absent. The configuration binder appends to that list, so
// web-server PostConfigure calls ApplyConfiguredMethods and replaces it from the raw section.
// Checked-in appsettings lists Passkey only so a host with empty Entra settings still boots;
// listing Microsoft365 is what registers the Entra scheme. ConfigurationLists reads the raw
// section for scheme registration, which runs before options validation. A missing Methods
// section follows the initializer. Publish sets SignInOptions:IncludeMicrosoft365 from the
// entra-enabled parameter. True appends Microsoft365 when the list does not already contain it
// and never replaces another method. The browser does not bind this type; it renders the offered
// list from GetSignInMethods.
// ApplyConfiguredMethods: Replaces Methods from configuration. A missing Methods section keeps both
// methods. Names that do not parse are left for SignInOptionsValidator.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public sealed class SignInOptions
{
  public const string SectionName = "SignInOptions";

  public const string IncludeMicrosoft365Key = "IncludeMicrosoft365";

  public List<SignInMethod> Methods { get; set; } = [SignInMethod.Passkey, SignInMethod.Microsoft365];

  public bool Lists(SignInMethod signInMethod) => Methods.Contains(signInMethod);

  public void ApplyConfiguredMethods(IConfiguration configuration)
  {
    IConfigurationSection configurationSection = configuration.GetSection($"{SectionName}:Methods");
    if (!configurationSection.Exists())
    {
      Methods = [SignInMethod.Passkey, SignInMethod.Microsoft365];
      return;
    }

    List<SignInMethod> configured = [];
    foreach (IConfigurationSection childConfigurationSection in configurationSection.GetChildren())
    {
      if (Enum.TryParse(childConfigurationSection.Value, ignoreCase: false, out SignInMethod parsedSignInMethod) && Enum.IsDefined(parsedSignInMethod))
      {
        configured.Add(parsedSignInMethod);
      }
    }

    AppendRequestedMicrosoft365(configuration, configured);
    Methods = configured;
  }

  public static bool ConfigurationLists(IConfiguration configuration, SignInMethod signInMethod)
  {
    IConfigurationSection configurationSection = configuration.GetSection($"{SectionName}:Methods");
    if (!configurationSection.Exists())
    {
      return signInMethod is SignInMethod.Passkey or SignInMethod.Microsoft365;
    }

    foreach (IConfigurationSection childConfigurationSection in configurationSection.GetChildren())
    {
      if (Enum.TryParse(childConfigurationSection.Value, ignoreCase: false, out SignInMethod parsedSignInMethod)
        && Enum.IsDefined(parsedSignInMethod)
        && parsedSignInMethod == signInMethod)
      {
        return true;
      }
    }

    return signInMethod == SignInMethod.Microsoft365 && RequestsMicrosoft365(configuration);
  }

  public static bool RequestsMicrosoft365(IConfiguration configuration)
  {
    string? value = configuration[$"{SectionName}:{IncludeMicrosoft365Key}"];
    return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
      || string.Equals(value, "1", StringComparison.OrdinalIgnoreCase);
  }

  private static void AppendRequestedMicrosoft365(IConfiguration configuration, List<SignInMethod> configured)
  {
    if (RequestsMicrosoft365(configuration) && !configured.Contains(SignInMethod.Microsoft365))
    {
      configured.Add(SignInMethod.Microsoft365);
    }
  }
}
