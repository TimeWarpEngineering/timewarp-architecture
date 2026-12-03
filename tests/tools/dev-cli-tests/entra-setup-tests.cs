// ReSharper disable InconsistentNaming
namespace EntraSetup_;

internal class UnionRedirectUris_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<UnionRedirectUris_Given_>();

  public static Task ExistingPlusDesired_Should_PreserveFirstSeenOrderAndSkipDuplicates()
  {
    IReadOnlyList<string> union = EntraRedirectUris.UnionRedirectUris(
      ["https://localhost:63611/signin-oidc", "https://already.example/signin-oidc"],
      ["https://localhost:63611/signin-oidc", "https://localhost:63610/signin-oidc", ""]);

    union.ShouldBe(
    [
      "https://localhost:63611/signin-oidc",
      "https://already.example/signin-oidc",
      "https://localhost:63610/signin-oidc"
    ]);
    return Task.CompletedTask;
  }

  public static Task CaseInsensitiveDuplicate_Should_KeepFirstCasing()
  {
    IReadOnlyList<string> union = EntraRedirectUris.UnionRedirectUris(
      ["https://LocalHost:63611/signin-oidc"],
      ["https://localhost:63611/signin-oidc"]);

    union.ShouldBe(["https://LocalHost:63611/signin-oidc"]);
    return Task.CompletedTask;
  }
}

internal class BuildDesiredRedirectUris_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<BuildDesiredRedirectUris_Given_>();

  public static Task Defaults_Should_IncludeWebServerAndIngress()
  {
    IReadOnlyList<string> uris = EntraRedirectUris.BuildDesiredRedirectUris(null, []);
    uris.ShouldBe(
    [
      EntraSetup.WebServerHttpsRedirect,
      EntraSetup.IngressHttpsRedirect
    ]);
    return Task.CompletedTask;
  }

  public static Task PublicOrigin_Should_AppendSigninOidcWithoutDoubling()
  {
    IReadOnlyList<string> fromHost = EntraRedirectUris.BuildDesiredRedirectUris("https://arch.timewarp.work/", []);
    fromHost.ShouldContain("https://arch.timewarp.work/signin-oidc");

    IReadOnlyList<string> already = EntraRedirectUris.BuildDesiredRedirectUris(
      "https://arch.timewarp.work/signin-oidc",
      []);
    already.ShouldContain("https://arch.timewarp.work/signin-oidc");
    already.Count(uri => uri.Contains("arch.timewarp.work", StringComparison.Ordinal)).ShouldBe(1);
    return Task.CompletedTask;
  }
}

internal class MaskSecret_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<MaskSecret_Given_>();

  public static Task NonEmpty_Should_NotContainPlaintext()
  {
    const string secret = "super-secret-value";
    string masked = EntraSetup.MaskSecret(secret);
    masked.ShouldBe(EntraSetup.MaskedSecret);
    masked.ShouldNotContain(secret);
    EntraSetup.MaskSecret(null).ShouldBe("(not set)");
    EntraSetup.MaskSecret("").ShouldBe("(not set)");
    return Task.CompletedTask;
  }
}

internal class ReseedSiteSettingsKey_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ReseedSiteSettingsKey_Should_>();

  public static Task Be_The_Authentication_Entra_Flag()
  {
    EntraSetup.ReseedSiteSettingsKey.ShouldBe("Authentication:Entra:ReseedSiteSettings");
    EntraSetup.ObsoleteTrustedTenants0Key.ShouldBe("Authentication:Entra:TrustedTenants:0");
    return Task.CompletedTask;
  }
}

internal class ParseUserSecretsList_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ParseUserSecretsList_Given_>();

  public static Task KeyEqualsValue_Should_SplitOnFirstSeparator()
  {
    const string stdout = """
      SignInOptions:Methods:0 = Passkey
      Authentication:Entra:ClientSecret = a=b=c
      junk line
      """;
    Dictionary<string, string> secrets = EntraUserSecrets.ParseUserSecretsList(stdout);
    secrets[EntraSetup.PasskeyMethodKey].ShouldBe("Passkey");
    secrets[EntraSetup.ClientSecretKey].ShouldBe("a=b=c");
    EntraUserSecrets.HasClientSecret(secrets).ShouldBeTrue();
    return Task.CompletedTask;
  }
}

internal class FormatInvocation_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FormatInvocation_Given_>();

  public static Task DisplayNameWithSpaces_Should_BeQuoted()
  {
    string line = EntraSetup.FormatInvocation(
      "az",
      ["ad", "app", "list", "--display-name", "TimeWarp Architecture Dev"]);
    line.ShouldBe("az ad app list --display-name \"TimeWarp Architecture Dev\"");
    line.ShouldNotContain("password");
    return Task.CompletedTask;
  }
}

internal class TryFindExactAppIds_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TryFindExactAppIds_Given_>();

  public static Task ExactDisplayName_Should_ReturnAppId()
  {
    const string json = """
      [{"appId":"11111111-1111-1111-1111-111111111111","displayName":"TimeWarp Architecture Dev"}]
      """;
    EntraAzJson.TryFindExactAppIds(json, EntraSetup.DefaultDisplayName, out IReadOnlyList<string> ids)
      .ShouldBeTrue();
    ids.ShouldBe(["11111111-1111-1111-1111-111111111111"]);
    return Task.CompletedTask;
  }

  public static Task EmptyArray_Should_ReturnNoIds()
  {
    EntraAzJson.TryFindExactAppIds("[]", EntraSetup.DefaultDisplayName, out IReadOnlyList<string> ids)
      .ShouldBeTrue();
    ids.ShouldBeEmpty();
    return Task.CompletedTask;
  }
}

internal class TryReadAccount_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TryReadAccount_Given_>();

  public static Task TenantAndUser_Should_Parse()
  {
    const string json = """{"tenantId":"00000000-0000-0000-0000-000000000001","user":"dev@example.com"}""";
    EntraAzJson.TryReadAccount(json, out string tenantId, out string user).ShouldBeTrue();
    tenantId.ShouldBe("00000000-0000-0000-0000-000000000001");
    user.ShouldBe("dev@example.com");
    return Task.CompletedTask;
  }
}

internal class CredentialDisplayName_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CredentialDisplayName_Given_>();

  public static Task UtcTimestamp_Should_UseDevYyyyMMdd()
  {
    DateTimeOffset timestamp = new(2026, 9, 15, 23, 0, 0, TimeSpan.Zero);
    EntraSetup.CredentialDisplayName(timestamp).ShouldBe("dev-20260915");
    return Task.CompletedTask;
  }
}

internal class TryDecideMintClientSecret_Given_
{
  private const string ClientA = "11111111-1111-1111-1111-111111111111";
  private const string ClientB = "22222222-2222-2222-2222-222222222222";
  private const string TenantA = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
  private const string TenantB = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TryDecideMintClientSecret_Given_>();

  public static Task NewSecret_Should_MintEvenWhenListFailed()
  {
    EntraClientSecrets.TryDecideMintClientSecret(
      newSecret: true,
      listSucceeded: false,
      hasExistingClientSecret: true,
      existingClientId: ClientA,
      existingTenantId: TenantA,
      targetClientId: ClientA,
      targetTenantId: TenantA,
      out bool mint,
      out bool appRegistrationChanged).ShouldBeTrue();
    mint.ShouldBeTrue();
    appRegistrationChanged.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task ListFailedWithoutNewSecret_Should_AbortWithoutMint()
  {
    EntraClientSecrets.TryDecideMintClientSecret(
      newSecret: false,
      listSucceeded: false,
      hasExistingClientSecret: false,
      existingClientId: null,
      existingTenantId: null,
      targetClientId: ClientA,
      targetTenantId: TenantA,
      out bool mint,
      out bool appRegistrationChanged).ShouldBeFalse();
    mint.ShouldBeFalse();
    appRegistrationChanged.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task ListSucceededWithoutSecret_Should_Mint()
  {
    EntraClientSecrets.TryDecideMintClientSecret(
      newSecret: false,
      listSucceeded: true,
      hasExistingClientSecret: false,
      existingClientId: null,
      existingTenantId: null,
      targetClientId: ClientA,
      targetTenantId: TenantA,
      out bool mint,
      out bool appRegistrationChanged).ShouldBeTrue();
    mint.ShouldBeTrue();
    appRegistrationChanged.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task ListSucceededWithSecretSameApp_Should_Skip()
  {
    EntraClientSecrets.TryDecideMintClientSecret(
      newSecret: false,
      listSucceeded: true,
      hasExistingClientSecret: true,
      existingClientId: ClientA,
      existingTenantId: TenantA,
      targetClientId: ClientA,
      targetTenantId: TenantA,
      out bool mint,
      out bool appRegistrationChanged).ShouldBeTrue();
    mint.ShouldBeFalse();
    appRegistrationChanged.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task SameAppDifferentCasing_Should_Skip()
  {
    EntraClientSecrets.TryDecideMintClientSecret(
      newSecret: false,
      listSucceeded: true,
      hasExistingClientSecret: true,
      existingClientId: ClientA.ToUpperInvariant(),
      existingTenantId: $"{{{TenantA}}}",
      targetClientId: ClientA,
      targetTenantId: TenantA,
      out bool mint,
      out bool appRegistrationChanged).ShouldBeTrue();
    mint.ShouldBeFalse();
    appRegistrationChanged.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task ChangedApp_Should_Mint()
  {
    EntraClientSecrets.TryDecideMintClientSecret(
      newSecret: false,
      listSucceeded: true,
      hasExistingClientSecret: true,
      existingClientId: ClientA,
      existingTenantId: TenantA,
      targetClientId: ClientB,
      targetTenantId: TenantA,
      out bool mint,
      out bool appRegistrationChanged).ShouldBeTrue();
    mint.ShouldBeTrue();
    appRegistrationChanged.ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task ChangedTenant_Should_Mint()
  {
    EntraClientSecrets.TryDecideMintClientSecret(
      newSecret: false,
      listSucceeded: true,
      hasExistingClientSecret: true,
      existingClientId: ClientA,
      existingTenantId: TenantA,
      targetClientId: ClientA,
      targetTenantId: TenantB,
      out bool mint,
      out bool appRegistrationChanged).ShouldBeTrue();
    mint.ShouldBeTrue();
    appRegistrationChanged.ShouldBeTrue();
    return Task.CompletedTask;
  }
}

internal class MintClientSecretMessages_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<MintClientSecretMessages_Given_>();

  public static Task ChangedApp_DryRunTranscript_Should_NameTheReasonAndMaskTheSecret()
  {
    const string oldClient = "11111111-1111-1111-1111-111111111111";
    string changed = EntraClientSecrets.FormatAppRegistrationChangedMessage(oldClient, "Contoso, Ltd");
    changed.ShouldBe(
      "App registration changed (was `11111111-1111-1111-1111-111111111111` in `Contoso, Ltd`); minting a new client secret.");
    changed.ShouldNotContain("password");

    string decision = EntraClientSecrets.FormatMintDryRunDecision(
      mint: true,
      newSecret: false,
      appRegistrationChanged: true);
    decision.ShouldBe("dry-run: minting a client secret (app registration changed).");

    string invocation = EntraSetup.FormatInvocation(
      "az",
      [
        "ad",
        "app",
        "credential",
        "reset",
        "--id",
        oldClient,
        "--append",
        "--display-name",
        "dev-20260917",
        "--years",
        "1",
        "--query",
        "password",
        "-o",
        "tsv"
      ]);
    invocation.ShouldBe(
      "az ad app credential reset --id 11111111-1111-1111-1111-111111111111 --append --display-name dev-20260917 --years 1 --query password -o tsv");
    invocation.ShouldNotContain(EntraSetup.MaskedSecret);

    EntraClientSecrets.FormatClientSecretSummary(minted: true, appRegistrationChanged: true)
      .ShouldBe("******** (minted: app registration changed)");
    EntraClientSecrets.FormatMintDryRunDecision(mint: false, newSecret: false, appRegistrationChanged: false)
      .ShouldBe("dry-run: keeping the existing client secret.");
    return Task.CompletedTask;
  }

  public static Task StoredClientIdMismatch_Should_PointAtSetup()
  {
    const string stored = "11111111-1111-1111-1111-111111111111";
    const string found = "22222222-2222-2222-2222-222222222222";
    EntraClientSecrets.StoredClientIdDiffersFromFoundApp(stored, found).ShouldBeTrue();
    EntraClientSecrets.StoredClientIdDiffersFromFoundApp(stored, stored.ToUpperInvariant()).ShouldBeFalse();
    EntraClientSecrets.StoredClientIdDiffersFromFoundApp(stored, null).ShouldBeFalse();
    EntraClientSecrets.FormatClientIdMismatchWarning(stored, found)
      .ShouldContain("dev entra setup");
    EntraClientSecrets.FormatClientIdMismatchWarning(stored, found)
      .ShouldContain(stored);
    EntraClientSecrets.FormatClientIdMismatchWarning(stored, found)
      .ShouldContain(found);
    return Task.CompletedTask;
  }
}

internal class Microsoft365MethodList_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Microsoft365MethodList_Given_>();

  public static Task EmptySecrets_Beside_Passkey_Should_AppendAtTheNextIndex()
  {
    Dictionary<string, string> secrets = [];
    EntraUserSecrets.Microsoft365MethodKeyToAdd(["Passkey"], secrets)
      .ShouldBe(EntraSetup.SignInMethodsPrefix + "1");
    EntraUserSecrets.Microsoft365MethodKeysToRemove(secrets).ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task CheckedIn_Microsoft365_Should_WriteNothing()
  {
    EntraUserSecrets.Microsoft365MethodKeyToAdd([EntraSetup.Microsoft365MethodName], new Dictionary<string, string>())
      .ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Secret_Index_Zero_Microsoft365_Should_Stay()
  {
    Dictionary<string, string> secrets = new(StringComparer.Ordinal)
    {
      [EntraSetup.PasskeyMethodKey] = EntraSetup.Microsoft365MethodName
    };
    EntraUserSecrets.Microsoft365MethodKeyToAdd(["Passkey"], secrets).ShouldBeNull();
    EntraUserSecrets.MergeSignInMethods(["Passkey"], secrets).ShouldBe([EntraSetup.Microsoft365MethodName]);
    EntraUserSecrets.Microsoft365MethodKeysToRemove(secrets).ShouldBe([EntraSetup.PasskeyMethodKey]);
    return Task.CompletedTask;
  }

  public static Task Later_Secret_Index_Should_Append_Past_It()
  {
    Dictionary<string, string> secrets = new()
    {
      [EntraSetup.SignInMethodsPrefix + "3"] = "Passkey"
    };
    EntraUserSecrets.Microsoft365MethodKeyToAdd(["Passkey"], secrets)
      .ShouldBe(EntraSetup.SignInMethodsPrefix + "4");
    return Task.CompletedTask;
  }

  public static Task CheckedIn_File_Should_Read_The_Methods_Array()
  {
    string path = Path.Combine(Path.GetTempPath(), "sign-in-methods-" + Guid.NewGuid().ToString("N") + ".json");
    File.WriteAllText(path, """{"SignInOptions":{"Methods":["Passkey"]}}""");
    try
    {
      EntraUserSecrets.ReadCheckedInSignInMethods(path).ShouldBe(["Passkey"]);
      EntraUserSecrets.ReadCheckedInSignInMethods(path + ".missing").ShouldBeEmpty();
    }
    finally
    {
      File.Delete(path);
    }

    return Task.CompletedTask;
  }
}
