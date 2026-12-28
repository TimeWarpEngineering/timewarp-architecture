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
    FooterLink validFooterLink = new("Docs", "https://example.org", FooterIcon.Link);
    const string nameError = "Link 2 needs a nonblank name of up to 64 characters without control characters.";
    const string addressError = "Link 2 needs a blank, HTTPS or mailto: address of up to 2048 characters.";
    (FooterLink Link, string Error)[] invalid =
    [
      (validFooterLink with { Name = " " }, nameError),
      (validFooterLink with { Name = new string('x', FooterLink.MaxNameLength + 1) }, nameError),
      (validFooterLink with { Address = "https://example.org/" + new string('x', FooterLink.MaxAddressLength) }, addressError),
      (validFooterLink with { Address = "javascript:alert(1)" }, addressError),
      (validFooterLink with { Address = "http://example.org" }, addressError),
      (validFooterLink with { Address = "mailto:" }, addressError),
      (validFooterLink with { Address = "https://" }, addressError),
      (validFooterLink with { FooterIcon = (FooterIcon)999 }, "Link 2 needs a listed icon."),
      (null!, "Link 2 is missing.")
    ];
    foreach ((FooterLink footerLink, string error) in invalid)
    {
      validator.Validate(new UpdateFooterLinks.Command { Links = [validFooterLink, footerLink] })
        .Errors.Single().ErrorMessage.ShouldBe(error);
    }

    validator.Validate(new UpdateFooterLinks.Command
    {
      Links = Enumerable.Repeat(validFooterLink, FooterLink.MaxLinks + 1).ToList()
    }).Errors.Single().ErrorMessage.ShouldBe("Use at most 12 footer links.");
    validator.Validate(new UpdateFooterLinks.Command()).Errors.Single().ErrorMessage.ShouldBe("Provide a footer link list, even if empty.");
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
    FooterLink firstFooterLink = new("Contact", "mailto:hello@example.org", FooterIcon.Email);
    FooterLink lastFooterLink = new("Docs", "https://example.org/docs", FooterIcon.Link);
    List<FooterLink> links = [firstFooterLink, new("Hidden", "", FooterIcon.X), lastFooterLink];
    try
    {
      (await PutFooterLinksAsync(httpClient, links, originalResponse.Version)).StatusCode.ShouldBe(HttpStatusCode.OK);
      (await PutFooterLinksAsync(httpClient, [], originalResponse.Version)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
      GetSiteSettings.Response storedResponse = await ReadSettingsAsync(httpClient);
      storedResponse.FooterLinks.ShouldBe(links);
      string json = await anonymousHttpClient.GetStringAsync("api/settings/footer-links");
      using JsonDocument jsonDocument = JsonDocument.Parse(json);
      jsonDocument.RootElement.EnumerateObject().Select(jsonProperty => jsonProperty.Name).ShouldBe(["links"]);
      foreach (JsonElement jsonElement in jsonDocument.RootElement.GetProperty("links").EnumerateArray())
      {
        jsonElement.EnumerateObject().Select(jsonProperty => jsonProperty.Name).Order(StringComparer.Ordinal)
          .ShouldBe(["address", "footerIcon", "name"]);
      }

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
