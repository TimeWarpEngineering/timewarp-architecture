#region Purpose
// Verify footer validation, write authorization, optimistic concurrency and the exact public projection.
#endregion

namespace SiteSettingsEndpoints_;

using static TimeWarp.Architecture.Web.Server.Integration.Tests.Features.Identity.Infrastructure.CredentialCeremonyHelpers;

internal partial class Returns_
{
  public static Task Footer_Should_Reject_Invalid_Entries_And_Oversized_Lists()
  {
    UpdateFooterLinks.Validator validator = new();
    FooterLink validFooterLink = new("Docs", "https://example.org", "Link");
    FooterLink[] invalid =
    [
      validFooterLink with { Name = " " },
      validFooterLink with { Name = new string('x', FooterLink.MaxNameLength + 1) },
      validFooterLink with { Address = "https://example.org/" + new string('x', FooterLink.MaxAddressLength) },
      validFooterLink with { Address = "javascript:alert(1)" },
      validFooterLink with { Address = "http://example.org" },
      validFooterLink with { Address = "mailto:" },
      validFooterLink with { Address = "https://" },
      validFooterLink with { Icon = "Other" },
      null!
    ];
    foreach (FooterLink footerLink in invalid)
    {
      validator.Validate(new UpdateFooterLinks.Command { Links = [footerLink] }).IsValid.ShouldBeFalse();
    }

    validator.Validate(new UpdateFooterLinks.Command
    {
      Links = Enumerable.Repeat(validFooterLink, FooterLink.MaxLinks + 1).ToList()
    }).IsValid.ShouldBeFalse();
    validator.Validate(new UpdateFooterLinks.Command()).IsValid.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static async Task Member_Put_Footer_Links_Should_403()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId]);
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    (await PutFooterLinksAsync(httpClient, [], 0)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task Footer_Should_Publish_Only_Addressed_Links_In_Order()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await GrantAdministratorAsync(principalId);
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    using HttpClient anonymousHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    GetSiteSettings.Response originalResponse = await ReadSettingsAsync(httpClient);
    originalResponse.FooterLinks.Select(footerLink => footerLink.Name).ShouldBe(
      ["GitHub", "X", "Discord", "LinkedIn", "YouTube", "Email"]);
    originalResponse.FooterLinks.ShouldAllBe(footerLink => footerLink.Address.Length == 0);
    FooterLink firstFooterLink = new("Contact", "mailto:hello@example.org", "Email");
    FooterLink lastFooterLink = new("Docs", "https://example.org/docs", "Link");
    List<FooterLink> links = [firstFooterLink, new("Hidden", "", "X"), lastFooterLink];
    try
    {
      (await PutFooterLinksAsync(httpClient, links, originalResponse.Version)).StatusCode.ShouldBe(HttpStatusCode.OK);
      (await PutFooterLinksAsync(httpClient, [], originalResponse.Version)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
      GetSiteSettings.Response storedResponse = await ReadSettingsAsync(httpClient);
      storedResponse.FooterLinks.ShouldBe(links);
      string json = await anonymousHttpClient.GetStringAsync("api/settings/footer-links");
      using JsonDocument jsonDocument = JsonDocument.Parse(json);
      jsonDocument.RootElement.EnumerateObject().Select(jsonProperty => jsonProperty.Name).ShouldBe(["links"]);
      JsonSerializer.Deserialize<GetFooterLinks.Response>(json, ContractSerializationDefaults.JsonSerializerOptions)!
        .Links.ShouldBe([firstFooterLink, lastFooterLink]);
      (await PutFooterLinksAsync(httpClient, [], storedResponse.Version)).StatusCode.ShouldBe(HttpStatusCode.OK);
      string empty = await anonymousHttpClient.GetStringAsync("api/settings/footer-links");
      JsonSerializer.Deserialize<GetFooterLinks.Response>(empty, ContractSerializationDefaults.JsonSerializerOptions)!
        .Links.ShouldBeEmpty();
    }
    finally
    {
      GetSiteSettings.Response currentResponse = await ReadSettingsAsync(httpClient);
      (await PutFooterLinksAsync(httpClient, originalResponse.FooterLinks, currentResponse.Version)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }
  }

  private static Task<HttpResponseMessage> PutFooterLinksAsync(HttpClient httpClient, List<FooterLink> links, long version) =>
    httpClient.PutAsync("api/settings/footer-links", new StringContent(
      JsonSerializer.Serialize(new { links, version }, ContractSerializationDefaults.JsonSerializerOptions),
      Encoding.UTF8, "application/json"));
}
