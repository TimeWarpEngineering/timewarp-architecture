#region Purpose
// SiteSettings tenant acceptance: restricted list, any tenant, and list normalization.
#endregion

namespace SiteSettingsTenantAcceptance_;

internal class SiteSettings_Given_
{
  private static readonly Guid Home = Guid.Parse("00000000-0000-0000-0000-000000000001");
  private static readonly Guid Other = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SiteSettings_Given_>();

  public static Task Create_Should_Start_Restricted_Empty_And_Initialized()
  {
    SiteSettings siteSettings = SiteSettings.Create();
    siteSettings.EntraTenantAcceptanceMode.ShouldBe(EntraTenantAcceptanceMode.Restricted);
    siteSettings.EntraAcceptedTenants.ShouldBeEmpty();
    siteSettings.EntraTenantAcceptanceInitialized.ShouldBeTrue();
    siteSettings.AcceptsEntraTenant(Home).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Restricted_Should_Accept_Only_Listed_Tenants()
  {
    SiteSettings siteSettings = SiteSettings.Create(entraAcceptedTenants: [EntraAcceptedTenant.IdOnly(Home)]);
    siteSettings.AcceptsEntraTenant(Home).ShouldBeTrue();
    siteSettings.AcceptsEntraTenant(Other).ShouldBeFalse();
    siteSettings.AcceptsEntraTenant(Guid.Empty).ShouldBeFalse();
    siteSettings.AcceptsEntraTenant(EntraTenantIds.Consumers).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Any_Should_Accept_A_Different_Non_Empty_Tid()
  {
    SiteSettings siteSettings = SiteSettings.Create(
      entraTenantAcceptanceMode: EntraTenantAcceptanceMode.Any,
      entraAcceptedTenants: [EntraAcceptedTenant.IdOnly(Home)]);
    siteSettings.AcceptsEntraTenant(Other).ShouldBeTrue();
    siteSettings.AcceptsEntraTenant(EntraTenantIds.Consumers).ShouldBeTrue();
    siteSettings.AcceptsEntraTenant(Guid.Empty).ShouldBeFalse();
    siteSettings.EntraAcceptedTenants.ShouldBe([EntraAcceptedTenant.IdOnly(Home)]);
    return Task.CompletedTask;
  }

  public static Task Replace_Should_Collapse_Duplicates_Sort_And_Mark_Initialized()
  {
    SiteSettings siteSettings = SiteSettings.Create(entraTenantAcceptanceInitialized: false);
    siteSettings.ReplaceEntraTenantAcceptance(
      EntraTenantAcceptanceMode.Restricted,
      [EntraAcceptedTenant.IdOnly(Other), EntraAcceptedTenant.IdOnly(Home), EntraAcceptedTenant.IdOnly(Home)]);
    siteSettings.EntraTenantAcceptanceInitialized.ShouldBeTrue();
    EntraTenantIds.TryNormalize(
      [EntraAcceptedTenant.IdOnly(Other), EntraAcceptedTenant.IdOnly(Home), EntraAcceptedTenant.IdOnly(Home)],
      out IReadOnlyList<EntraAcceptedTenant> expected,
      out string? error)
      .ShouldBeTrue(error);
    siteSettings.EntraAcceptedTenants.ShouldBe(expected);
    return Task.CompletedTask;
  }

  public static Task ReplacePolicy_Should_Keep_Tenant_Acceptance()
  {
    SiteSettings siteSettings = SiteSettings.Create(
      entraTenantAcceptanceMode: EntraTenantAcceptanceMode.Any,
      entraAcceptedTenants: [EntraAcceptedTenant.IdOnly(Home)]);
    siteSettings.ReplacePolicy(true, true, PasskeyPromptMode.Required);
    siteSettings.EntraTenantAcceptanceMode.ShouldBe(EntraTenantAcceptanceMode.Any);
    siteSettings.EntraAcceptedTenants.ShouldBe([EntraAcceptedTenant.IdOnly(Home)]);
    return Task.CompletedTask;
  }

  public static Task Empty_Guid_Should_Throw()
  {
    Should.Throw<ArgumentException>(() =>
      SiteSettings.Create(entraAcceptedTenants: [EntraAcceptedTenant.IdOnly(Guid.Empty)]));
    return Task.CompletedTask;
  }

  public static Task Parse_Should_Accept_Blank_And_Separators_And_Reject_Text()
  {
    EntraTenantIds.TryParse("  ", out IReadOnlyList<Guid> blank, out string? blankError).ShouldBeTrue(blankError);
    blank.ShouldBeEmpty();

    string text = $"{Other}, {Home}\n{Home}";
    EntraTenantIds.TryParse(text, out IReadOnlyList<Guid> parsed, out string? error).ShouldBeTrue(error);
    parsed.Count.ShouldBe(2);
    parsed.ShouldContain(Home);
    parsed.ShouldContain(Other);

    EntraTenantIds.TryParse("not-a-guid", out _, out string? parseError).ShouldBeFalse();
    parseError.ShouldNotBeNull();
    parseError.ShouldContain("not-a-guid");
    return Task.CompletedTask;
  }

  public static Task Json_Should_Round_Trip_And_Ignore_Garbage()
  {
    string json = EntraTenantIds.ToJson([EntraAcceptedTenant.IdOnly(Home)]);
    EntraTenantIds.FromJson(json).ShouldBe([EntraAcceptedTenant.IdOnly(Home)]);
    json.ShouldContain("\"tenantId\"");
    json.ShouldContain("\"domain\":null");
    EntraTenantIds.FromJson("not-json").ShouldBeEmpty();
    EntraTenantIds.FromJson(null).ShouldBeEmpty();
    EntraTenantIds.FromJson($"[\"{Home:D}\"]").ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task Normalize_Should_Keep_One_Domain_And_Refuse_A_Conflict()
  {
    EntraAcceptedTenant bareEntraAcceptedTenant = EntraAcceptedTenant.IdOnly(Home);
    EntraAcceptedTenant namedEntraAcceptedTenant = new(Home, " Contoso.COM ");
    EntraTenantIds.TryNormalize([bareEntraAcceptedTenant, namedEntraAcceptedTenant], out IReadOnlyList<EntraAcceptedTenant> kept, out string? error)
      .ShouldBeTrue(error);
    kept.ShouldBe([new EntraAcceptedTenant(Home, "contoso.com")]);

    EntraTenantIds.TryNormalize(
      [new EntraAcceptedTenant(Home, "contoso.com"), new EntraAcceptedTenant(Home, "fabrikam.com")],
      out _,
      out string? conflict)
      .ShouldBeFalse();
    conflict.ShouldNotBeNull();
    conflict.ShouldContain(Home.ToString("D"));
    return Task.CompletedTask;
  }

  public static Task Normalize_Should_Refuse_An_Invalid_Domain()
  {
    EntraTenantIds.TryNormalize([new EntraAcceptedTenant(Home, "not a domain")], out _, out string? error)
      .ShouldBeFalse();
    error.ShouldBe("'not a domain' is not a domain name.");
    return Task.CompletedTask;
  }
}
