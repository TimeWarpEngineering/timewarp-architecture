#region Purpose
// Entra tenant line formatting, organization reads, tenant id collection, and app display names.
#endregion

namespace EntraTenants_;

internal class FormatTenantLine_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FormatTenantLine_Given_>();

  public static Task ResolvedWithDomain_Should_IncludeNameDomainAndId()
  {
    EntraTenant entraTenant = new(
      "00000000-0000-0000-0000-000000000001",
      "Contoso, Ltd",
      "contoso.com",
      NameResolved: true);
    EntraTenants.FormatTenantLine(entraTenant)
      .ShouldBe("Contoso, Ltd (contoso.com) — 00000000-0000-0000-0000-000000000001");
    return Task.CompletedTask;
  }

  public static Task Unresolved_Should_ShowGuidAndNameUnavailable()
  {
    EntraTenant entraTenant = new(
      "74ca6706-93ef-4a23-b05a-e9ab17b7f86f",
      null,
      null,
      NameResolved: false);
    EntraTenants.FormatTenantLine(entraTenant)
      .ShouldBe("74ca6706-93ef-4a23-b05a-e9ab17b7f86f (name unavailable)");
    return Task.CompletedTask;
  }

  public static Task DomainOnlyResolved_Should_IncludeDomainAndId()
  {
    EntraTenant entraTenant = new(
      "74ca6706-93ef-4a23-b05a-e9ab17b7f86f",
      null,
      "gkenastongmail932.onmicrosoft.com",
      NameResolved: true);
    EntraTenants.FormatTenantLine(entraTenant)
      .ShouldBe("gkenastongmail932.onmicrosoft.com — 74ca6706-93ef-4a23-b05a-e9ab17b7f86f");
    return Task.CompletedTask;
  }
}

internal class TryReadOrganization_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TryReadOrganization_Given_>();

  public static Task HappyGraphPayload_Should_ParseDefaultDomain()
  {
    const string json = """
      {"value":[{"id":"00000000-0000-0000-0000-000000000001","displayName":"Contoso, Ltd","verifiedDomains":[{"name":"contoso.onmicrosoft.com","isDefault":false,"isInitial":true},{"name":"contoso.com","isDefault":true,"isInitial":false}]}]}
      """;
    EntraTenantJson.TryReadOrganization(json, out string? id, out string? displayName, out string? defaultDomain)
      .ShouldBeTrue();
    id.ShouldBe("00000000-0000-0000-0000-000000000001");
    displayName.ShouldBe("Contoso, Ltd");
    defaultDomain.ShouldBe("contoso.com");
    return Task.CompletedTask;
  }

  public static Task InvalidJson_Should_ReturnFalse()
  {
    EntraTenantJson.TryReadOrganization("{not-json", out _, out _, out _).ShouldBeFalse();
    return Task.CompletedTask;
  }
}

internal class TryReadTenantIdsFromTenantList_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TryReadTenantIdsFromTenantList_Given_>();

  public static Task TenantIdOrIdProperty_Should_CollectIds()
  {
    const string json = """
      [{"tenantId":"00000000-0000-0000-0000-000000000001"},{"id":"74ca6706-93ef-4a23-b05a-e9ab17b7f86f"}]
      """;
    EntraTenantJson.TryReadTenantIdsFromTenantList(json, out IReadOnlyList<string> ids).ShouldBeTrue();
    ids.ShouldBe(
    [
      "00000000-0000-0000-0000-000000000001",
      "74ca6706-93ef-4a23-b05a-e9ab17b7f86f"
    ]);
    return Task.CompletedTask;
  }
}

internal class CollectTenantIds_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CollectTenantIds_Given_>();

  public static Task Union_Should_DedupeCaseInsensitivePreserveFirstCasing()
  {
    IReadOnlyList<string> ids = EntraTenants.CollectTenantIds(
      ["aaaaaaaa-0000-0000-0000-000000000001", ""],
      ["AAAAAAAA-0000-0000-0000-000000000001", "74ca6706-93ef-4a23-b05a-e9ab17b7f86f"]);
    ids.ShouldBe(
    [
      "aaaaaaaa-0000-0000-0000-000000000001",
      "74ca6706-93ef-4a23-b05a-e9ab17b7f86f"
    ]);
    return Task.CompletedTask;
  }
}

internal class MergeTenant_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<MergeTenant_Given_>();

  public static Task ResolvedIncoming_Should_FillUnresolvedExisting()
  {
    EntraTenant existingEntraTenant = new("00000000-0000-0000-0000-000000000001", null, null, NameResolved: false);
    EntraTenant incomingEntraTenant = new(
      "00000000-0000-0000-0000-000000000001",
      "Contoso, Ltd",
      "contoso.com",
      NameResolved: true);
    EntraTenant mergedEntraTenant = EntraTenants.MergeTenant(existingEntraTenant, incomingEntraTenant);
    mergedEntraTenant.DisplayName.ShouldBe("Contoso, Ltd");
    mergedEntraTenant.DefaultDomain.ShouldBe("contoso.com");
    mergedEntraTenant.NameResolved.ShouldBeTrue();
    return Task.CompletedTask;
  }
}

internal class SelectTenant_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SelectTenant_Given_>();

  private static readonly EntraTenant ContosoEntraTenant = new(
    "00000000-0000-0000-0000-000000000001",
    "Contoso, Ltd",
    "contoso.com",
    NameResolved: true);

  private static readonly EntraTenant OtherEntraTenant = new(
    "74ca6706-93ef-4a23-b05a-e9ab17b7f86f",
    "Other Org",
    "other.example",
    NameResolved: true);

  public static Task MatchById_DifferentGuidCasing_Should_Select()
  {
    EntraTenant entraTenant = new(
      "aaaaaaaa-0000-0000-0000-000000000001",
      "Contoso, Ltd",
      "contoso.com",
      NameResolved: true);
    TenantSelection tenantSelection = EntraTenants.SelectTenant(
      [entraTenant, OtherEntraTenant],
      "AAAAAAAA-0000-0000-0000-000000000001");
    tenantSelection.TenantSelectionStatus.ShouldBe(TenantSelectionStatus.Selected);
    tenantSelection.SelectedEntraTenant.ShouldBe(entraTenant);
    return Task.CompletedTask;
  }

  public static Task MatchByDomain_Should_Select()
  {
    TenantSelection tenantSelection = EntraTenants.SelectTenant([ContosoEntraTenant, OtherEntraTenant], "contoso.com");
    tenantSelection.TenantSelectionStatus.ShouldBe(TenantSelectionStatus.Selected);
    tenantSelection.SelectedEntraTenant.ShouldBe(ContosoEntraTenant);
    return Task.CompletedTask;
  }

  public static Task MatchByDisplayName_CaseInsensitive_Should_Select()
  {
    TenantSelection tenantSelection = EntraTenants.SelectTenant([ContosoEntraTenant, OtherEntraTenant], "contoso, ltd");
    tenantSelection.TenantSelectionStatus.ShouldBe(TenantSelectionStatus.Selected);
    tenantSelection.SelectedEntraTenant.ShouldBe(ContosoEntraTenant);
    return Task.CompletedTask;
  }

  public static Task OmittedWithOneTenant_Should_Select()
  {
    TenantSelection tenantSelection = EntraTenants.SelectTenant([ContosoEntraTenant], null);
    tenantSelection.TenantSelectionStatus.ShouldBe(TenantSelectionStatus.Selected);
    tenantSelection.SelectedEntraTenant.ShouldBe(ContosoEntraTenant);
    return Task.CompletedTask;
  }

  public static Task OmittedWithTwoTenants_Should_BeAmbiguous()
  {
    TenantSelection tenantSelection = EntraTenants.SelectTenant([ContosoEntraTenant, OtherEntraTenant], "  ");
    tenantSelection.TenantSelectionStatus.ShouldBe(TenantSelectionStatus.Ambiguous);
    tenantSelection.SelectedEntraTenant.ShouldBeNull();
    tenantSelection.Candidates.Count.ShouldBe(2);
    return Task.CompletedTask;
  }

  public static Task ProvidedValueMatchesNothing_Should_BeNotFound()
  {
    TenantSelection tenantSelection = EntraTenants.SelectTenant([ContosoEntraTenant, OtherEntraTenant], "missing.example");
    tenantSelection.TenantSelectionStatus.ShouldBe(TenantSelectionStatus.NotFound);
    tenantSelection.Candidates.Count.ShouldBe(2);
    return Task.CompletedTask;
  }

  public static Task ProvidedDisplayNameMatchesTwo_Should_BeAmbiguous()
  {
    EntraTenant firstDefaultEntraTenant = new(
      "74ca6706-93ef-4a23-b05a-e9ab17b7f86f",
      "Default Directory",
      "one.onmicrosoft.com",
      NameResolved: true);
    EntraTenant secondDefaultEntraTenant = new(
      "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
      "Default Directory",
      "two.onmicrosoft.com",
      NameResolved: true);
    TenantSelection tenantSelection = EntraTenants.SelectTenant(
      [ContosoEntraTenant, firstDefaultEntraTenant, secondDefaultEntraTenant],
      "Default Directory");
    tenantSelection.TenantSelectionStatus.ShouldBe(TenantSelectionStatus.Ambiguous);
    tenantSelection.SelectedEntraTenant.ShouldBeNull();
    tenantSelection.Candidates.Count.ShouldBe(2);
    return Task.CompletedTask;
  }
}

internal class DefaultAppDisplayName_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<DefaultAppDisplayName_Given_>();

  public static Task WithDomain_Should_Suffix()
  {
    EntraAppLookup.DefaultAppDisplayName("contoso.com")
      .ShouldBe("TimeWarp Architecture Dev (contoso.com)");
    return Task.CompletedTask;
  }

  public static Task NullDomain_Should_ReturnBare()
  {
    EntraAppLookup.DefaultAppDisplayName(null).ShouldBe(EntraSetup.DefaultDisplayName);
    return Task.CompletedTask;
  }
}

internal class AppLookupNames_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AppLookupNames_Given_>();

  public static Task Default_Should_ReturnSuffixedThenLegacy()
  {
    IReadOnlyList<string> names = EntraAppLookup.AppLookupNames(null, "contoso.com");
    names.ShouldBe(
    [
      "TimeWarp Architecture Dev (contoso.com)",
      EntraSetup.DefaultDisplayName
    ]);
    return Task.CompletedTask;
  }

  public static Task ExplicitName_Should_ReturnOnlyThat()
  {
    IReadOnlyList<string> names = EntraAppLookup.AppLookupNames(" My App ", "contoso.com");
    names.ShouldBe(["My App"]);
    return Task.CompletedTask;
  }
}

internal class ResolveExistingApp_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ResolveExistingApp_Given_>();

  public static Task PreferSuffixed_Should_IgnoreLegacyIds()
  {
    EntraAppLookup.ResolveExistingApp(
      ["preferred-id"],
      ["legacy-a", "legacy-b"],
      out string? appId,
      out bool ambiguous);
    appId.ShouldBe("preferred-id");
    ambiguous.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task ReuseLegacy_WhenSuffixedMissing()
  {
    EntraAppLookup.ResolveExistingApp(
      [],
      ["legacy-id"],
      out string? appId,
      out bool ambiguous);
    appId.ShouldBe("legacy-id");
    ambiguous.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task TwoPreferred_Should_BeAmbiguous()
  {
    EntraAppLookup.ResolveExistingApp(
      ["a", "b"],
      ["legacy"],
      out string? appId,
      out bool ambiguous);
    appId.ShouldBeNull();
    ambiguous.ShouldBeTrue();
    return Task.CompletedTask;
  }
}

internal class PublicOriginMissingFromRedirectUris_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<PublicOriginMissingFromRedirectUris_Given_>();

  public static Task Missing_Should_BeTrue()
  {
    EntraAppLookup.PublicOriginMissingFromRedirectUris(
      "https://arch.timewarp.work",
      ["https://localhost:63611/signin-oidc"]).ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task PresentAsPrefix_Should_BeFalse()
  {
    EntraAppLookup.PublicOriginMissingFromRedirectUris(
      "https://arch.timewarp.work/",
      ["https://arch.timewarp.work/signin-oidc"]).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task NullOrigin_Should_BeFalse()
  {
    EntraAppLookup.PublicOriginMissingFromRedirectUris(
      null,
      ["https://localhost:63611/signin-oidc"]).ShouldBeFalse();
    return Task.CompletedTask;
  }
}

internal class SignInAudienceSummary_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SignInAudienceSummary_Given_>();

  public static Task WithDomain_Should_MentionAtDomain()
  {
    EntraAppLookup.SignInAudienceSummary("contoso.com")
      .ShouldBe(
        "Sign in with an @contoso.com account (single-tenant app). Other tenants' accounts must be invited as guests first.");
    return Task.CompletedTask;
  }

  public static Task WithoutDomain_Should_UseGenericWording()
  {
    EntraAppLookup.SignInAudienceSummary(null)
      .ShouldBe(
        "Sign in with an account from this tenant (single-tenant app). Other tenants' accounts must be invited as guests first.");
    return Task.CompletedTask;
  }

  public static Task MultiTenantNote_Should_Name_Admin_Policy_And_Account_Types()
  {
    string note = EntraAppLookup.MultiTenantAcceptanceNote();
    note.ShouldContain("/Admin/Authentication");
    note.ShouldContain("AzureADMultipleOrgs");
    note.ShouldContain("AzureADandPersonalMicrosoftAccount");
    note.ShouldContain("organizations");
    note.ShouldContain("9188040d-6c67-4c5b-b112-36a304b66dad");
    note.ShouldContain("no tenant blocklist");
    return Task.CompletedTask;
  }
}
