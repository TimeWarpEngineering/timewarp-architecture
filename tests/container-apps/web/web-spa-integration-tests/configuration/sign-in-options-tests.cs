#region Purpose
// Pins SignInOptions binding and the startup validator.
#endregion

#region Design
// No host. SignInOptions and SignInOptionsValidator live in web-application. The initializer lists
// Passkey and Microsoft365. The checked-in web-server section lists Passkey only. The SPA
// wwwroot file has no SignInOptions section. An unknown method name fails the validator, which
// reads the raw configuration. Empty lists and duplicates fail too. IncludeMicrosoft365
// appends Microsoft365 beside the configured list and does not replace index 0.
#endregion

namespace SignInOptions_;

using SignInOptions = TimeWarp.Architecture.Features.Identity.Application.SignInOptions;
using SignInOptionsValidator = TimeWarp.Architecture.Features.Identity.Application.SignInOptionsValidator;

[TestTag("Unit")]
internal class SignInOptions_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SignInOptions_Should_>();

  public static Task Default_To_Both_Methods_And_Reject_Empty_Duplicates_And_Undefined_Values()
  {
    IConfiguration emptyConfiguration = new ConfigurationBuilder().Build();
    SignInOptionsValidator signInOptionsValidator = new(emptyConfiguration);
    SignInOptions defaultsSignInOptions = new();
    defaultsSignInOptions.Methods.ShouldBe([SignInMethod.Passkey, SignInMethod.Microsoft365]);
    signInOptionsValidator.Validate(defaultsSignInOptions).IsValid.ShouldBeTrue();
    signInOptionsValidator.Validate(new SignInOptions { Methods = [SignInMethod.Microsoft365] }).IsValid.ShouldBeTrue();
    signInOptionsValidator.Validate(new SignInOptions { Methods = [] }).IsValid.ShouldBeFalse();
    signInOptionsValidator.Validate(new SignInOptions
    {
      Methods = [SignInMethod.Passkey, SignInMethod.Passkey]
    }).IsValid.ShouldBeFalse();
    signInOptionsValidator.Validate(new SignInOptions { Methods = [(SignInMethod)99] }).IsValid.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Reject_An_Unknown_Method_Name()
  {
    IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
      ["SignInOptions:Methods:0"] = "Nope"
    }).Build();
    SignInOptionsValidator signInOptionsValidator = new(configuration);
    signInOptionsValidator.Validate(new SignInOptions { Methods = [SignInMethod.Passkey] }).IsValid.ShouldBeFalse();

    IConfiguration wrongCaseConfiguration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
      ["SignInOptions:Methods:0"] = "microsoft365"
    }).Build();
    new SignInOptionsValidator(wrongCaseConfiguration)
      .Validate(new SignInOptions { Methods = [SignInMethod.Microsoft365] })
      .IsValid.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Replace_The_Initializer_With_The_Checked_In_Passkey_List()
  {
    SignInOptions serverSignInOptions = new();
    serverSignInOptions.Methods.ShouldBe([SignInMethod.Passkey, SignInMethod.Microsoft365]);
    serverSignInOptions.ApplyConfiguredMethods(LoadCheckedIn("source/container-apps/web/projects/web-server/appsettings.json"));
    serverSignInOptions.Methods.ShouldBe([SignInMethod.Passkey]);
    return Task.CompletedTask;
  }

  public static Task Leave_SignInOptions_Out_Of_The_Spa_Appsettings()
  {
    string json = File.ReadAllText(Path.Combine(
      RepoRoot(),
      "source/container-apps/web/projects/web-spa/wwwroot/appsettings.json"));
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    jsonDocument.RootElement.TryGetProperty("SignInOptions", out _).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Append_Microsoft365_When_Asked_And_Leave_Index_Zero_Alone()
  {
    SignInOptions appendedSignInOptions = new();
    appendedSignInOptions.ApplyConfiguredMethods(Methods("Passkey", includeMicrosoft365: "true"));
    appendedSignInOptions.Methods.ShouldBe([SignInMethod.Passkey, SignInMethod.Microsoft365]);
    SignInOptions.ConfigurationLists(Methods("Passkey", includeMicrosoft365: "true"), SignInMethod.Microsoft365)
      .ShouldBeTrue();
    SignInOptions.RequestsMicrosoft365(Methods("Passkey", includeMicrosoft365: "1")).ShouldBeTrue();

    SignInOptions untouchedSignInOptions = new();
    untouchedSignInOptions.ApplyConfiguredMethods(Methods("Passkey", includeMicrosoft365: null));
    untouchedSignInOptions.Methods.ShouldBe([SignInMethod.Passkey]);
    SignInOptions.ConfigurationLists(Methods("Passkey", includeMicrosoft365: "false"), SignInMethod.Microsoft365)
      .ShouldBeFalse();

    SignInOptions keptSignInOptions = new();
    keptSignInOptions.ApplyConfiguredMethods(Methods("Microsoft365", includeMicrosoft365: "false"));
    keptSignInOptions.Methods.ShouldBe([SignInMethod.Microsoft365]);
    return Task.CompletedTask;
  }

  private static IConfiguration Methods(string method, string? includeMicrosoft365)
  {
    Dictionary<string, string?> values = new()
    {
      ["SignInOptions:Methods:0"] = method
    };
    if (includeMicrosoft365 is not null)
    {
      values["SignInOptions:IncludeMicrosoft365"] = includeMicrosoft365;
    }

    return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
  }

  private static IConfiguration LoadCheckedIn(string relativePath)
  {
    using FileStream fileStream = File.OpenRead(Path.Combine(RepoRoot(), relativePath));
    using JsonDocument jsonDocument = JsonDocument.Parse(fileStream);
    Dictionary<string, string?> values = new(StringComparer.OrdinalIgnoreCase);
    Flatten(SignInOptions.SectionName, jsonDocument.RootElement.GetProperty(SignInOptions.SectionName), values);
    return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
  }

  private static void Flatten(string prefix, JsonElement element, Dictionary<string, string?> values)
  {
    if (element.ValueKind == JsonValueKind.Object)
    {
      foreach (JsonProperty jsonProperty in element.EnumerateObject())
      {
        if (jsonProperty.NameEquals("_comment"))
        {
          continue;
        }

        Flatten(prefix + ":" + jsonProperty.Name, jsonProperty.Value, values);
      }

      return;
    }

    if (element.ValueKind == JsonValueKind.Array)
    {
      int index = 0;
      foreach (JsonElement item in element.EnumerateArray())
      {
        Flatten(prefix + ":" + index, item, values);
        index++;
      }

      return;
    }

    values[prefix] = element.ValueKind switch
    {
      JsonValueKind.String => element.GetString(),
      JsonValueKind.Null => null,
      JsonValueKind.True => "true",
      JsonValueKind.False => "false",
      JsonValueKind.Number => element.GetRawText(),
      _ => throw new InvalidOperationException("SignInOptions JSON contains " + element.ValueKind + ".")
    };
  }

  private static string RepoRoot()
  {
    string? directory = AppContext.BaseDirectory;
    while (directory is not null && !File.Exists(Path.Combine(directory, "timewarp-architecture.slnx")))
    {
      directory = Path.GetDirectoryName(directory);
    }

    directory.ShouldNotBeNull();
    return directory;
  }
}
