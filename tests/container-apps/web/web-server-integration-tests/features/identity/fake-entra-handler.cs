#region Purpose
// Test double for the OpenIdConnect handler: challenge completes the Entra ticket from header values.
#endregion

namespace EntraChallenge_;

internal sealed class FakeEntraHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
  public FakeEntraHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> optionsMonitor,
    ILoggerFactory loggerFactory,
    UrlEncoder urlEncoder)
    : base(optionsMonitor, loggerFactory, urlEncoder)
  {
  }

  protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
    Task.FromResult(AuthenticateResult.NoResult());

  protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
  {
    await base.HandleChallengeAsync(properties).ConfigureAwait(false);
    Guid tenantId = Guid.TryParse(Request.Headers[FakeEntraHeaders.TenantId], out Guid parsedTenant) ? parsedTenant : Guid.Empty;
    Guid objectId = Guid.TryParse(Request.Headers[FakeEntraHeaders.ObjectId], out Guid parsedObject) ? parsedObject : Guid.Empty;
    string issuer = Request.Headers[FakeEntraHeaders.Issuer].ToString();
    if (string.IsNullOrWhiteSpace(issuer))
    {
      issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(tenantId));
    }

    ClaimsIdentity claimsIdentity = new(EntraLinkDefaults.Scheme);
    claimsIdentity.AddClaim(new Claim("tid", tenantId.ToString("D")));
    if (!string.Equals(Request.Headers[FakeEntraHeaders.OmitObjectId], "1", StringComparison.Ordinal))
    {
      claimsIdentity.AddClaim(new Claim("oid", objectId.ToString("D")));
    }

    claimsIdentity.AddClaim(new Claim("iss", issuer));
    string name = Request.Headers[FakeEntraHeaders.Name].ToString();
    claimsIdentity.AddClaim(new Claim("name", string.IsNullOrWhiteSpace(name) ? "Test User" : name));
    string preferredUsername = Request.Headers[FakeEntraHeaders.PreferredUsername].ToString();
    if (!string.IsNullOrWhiteSpace(preferredUsername))
    {
      claimsIdentity.AddClaim(new Claim("preferred_username", preferredUsername));
    }

    await EntraTicketHttp.HandleTicketAsync(
      Context,
      new ClaimsPrincipal(claimsIdentity),
      properties,
      Context.RequestAborted);
  }
}
