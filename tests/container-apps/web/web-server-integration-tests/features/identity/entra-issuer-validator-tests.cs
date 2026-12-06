#region Purpose
// Unit coverage for EntraIssuerValidator accept/reject paths (JsonWebToken and JwtSecurityToken).
#endregion

#region Design
// Host-free: builds compact JWTs and invokes EntraIssuerValidator.Validate directly. Pins the
// same iss == EntraIssuerMaterial.FromTenantId(tid) ordinal check wired on the named OIDC scheme.
#endregion

namespace EntraIssuerValidator_;

internal class Validate_Given_
{
  [ExternalId("Microsoft Entra mints the tenant id.")]
  private static readonly Guid TenantId = Guid.Parse("00000000-0000-0000-0000-000000000001");
  private static readonly TokenValidationParameters TokenValidationParameters = new();

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Validate_Given_>();

  public static Task Matching_JsonWebToken_Issuer_Should_Return_Issuer()
  {
    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TenantId));
    JsonWebToken securityJsonWebToken = CreateUnsignedJsonWebToken(issuer, TenantId);

    string accepted = EntraIssuerValidator.Validate(issuer, securityJsonWebToken, TokenValidationParameters);

    accepted.ShouldBe(issuer);
    return Task.CompletedTask;
  }

  public static Task Matching_JwtSecurityToken_Issuer_Should_Return_Issuer()
  {
    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TenantId));
    JwtSecurityToken jwtSecurityToken = CreateUnsignedJwtSecurityToken(issuer, TenantId);

    string accepted = EntraIssuerValidator.Validate(issuer, jwtSecurityToken, TokenValidationParameters);

    accepted.ShouldBe(issuer);
    return Task.CompletedTask;
  }

  public static Task Wrong_Issuer_Should_Throw()
  {
    string expectedIssuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TenantId));
    const string wrongIssuer = "https://login.microsoftonline.com/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/v2.0";
    JsonWebToken securityJsonWebToken = CreateUnsignedJsonWebToken(expectedIssuer, TenantId);

    Should.Throw<SecurityTokenInvalidIssuerException>
    (
      () => EntraIssuerValidator.Validate(wrongIssuer, securityJsonWebToken, TokenValidationParameters)
    );
    return Task.CompletedTask;
  }

  public static Task Missing_Issuer_Should_Throw()
  {
    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TenantId));
    JsonWebToken securityJsonWebToken = CreateUnsignedJsonWebToken(issuer, TenantId);

    Should.Throw<SecurityTokenInvalidIssuerException>
    (
      () => EntraIssuerValidator.Validate(" ", securityJsonWebToken, TokenValidationParameters)
    );
    return Task.CompletedTask;
  }

  public static Task Missing_Tid_Should_Throw()
  {
    string issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TenantId));
    string header = Base64UrlEncoder.Encode("""{"alg":"none","typ":"JWT"}""");
    string payload = Base64UrlEncoder.Encode($"{{\"iss\":\"{issuer}\"}}");
    JsonWebToken securityJsonWebToken = new($"{header}.{payload}.");

    Should.Throw<SecurityTokenInvalidIssuerException>
    (
      () => EntraIssuerValidator.Validate(issuer, securityJsonWebToken, TokenValidationParameters)
    );
    return Task.CompletedTask;
  }

  private static JsonWebToken CreateUnsignedJsonWebToken(string issuer, [ExternalId("Microsoft Entra mints the tenant id.")] Guid tenantId)
  {
    string header = Base64UrlEncoder.Encode("""{"alg":"none","typ":"JWT"}""");
    string payload = Base64UrlEncoder.Encode($"{{\"iss\":\"{issuer}\",\"tid\":\"{tenantId:D}\"}}");
    return new JsonWebToken($"{header}.{payload}.");
  }

  private static JwtSecurityToken CreateUnsignedJwtSecurityToken(string issuer, [ExternalId("Microsoft Entra mints the tenant id.")] Guid tenantId)
  {
    string compact = CreateUnsignedJsonWebToken(issuer, tenantId).EncodedToken;
    return new JwtSecurityToken(compact);
  }
}
