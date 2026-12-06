#region Purpose
// One lookup result: outcome, tenant id when found, and the status or issuer failure when not.
#endregion

#region Design
// Factories keep impossible combinations out of call sites. TenantId is empty unless Found.
// Domain is the normalized domain for every outcome except InvalidDomain, which keeps the
// trimmed input so the UI can quote it. StatusCode is set only for UnexpectedStatus.
#endregion

namespace TimeWarp.Identity;

public sealed record EntraTenantLookupResult
{
  private EntraTenantLookupResult(
    EntraTenantLookupOutcome entraTenantLookupOutcome,
    [ExternalId("Microsoft Entra mints the tenant id.")] Guid tenantId,
    string? domain,
    int? statusCode,
    EntraIssuerParseFailure entraIssuerParseFailure)
  {
    EntraTenantLookupOutcome = entraTenantLookupOutcome;
    TenantId = tenantId;
    Domain = domain;
    StatusCode = statusCode;
    EntraIssuerParseFailure = entraIssuerParseFailure;
  }

  public EntraTenantLookupOutcome EntraTenantLookupOutcome { get; }

  [ExternalId("Microsoft Entra mints the tenant id.")]
  public Guid TenantId { get; }

  public string? Domain { get; }

  public int? StatusCode { get; }

  public EntraIssuerParseFailure EntraIssuerParseFailure { get; }

  public static EntraTenantLookupResult Found([ExternalId("Microsoft Entra mints the tenant id.")] Guid tenantId, string domain) =>
    new(EntraTenantLookupOutcome.Found, tenantId, domain, null, EntraIssuerParseFailure.None);

  public static EntraTenantLookupResult NotFound(string domain) =>
    new(EntraTenantLookupOutcome.NotFound, Guid.Empty, domain, null, EntraIssuerParseFailure.None);

  public static EntraTenantLookupResult InvalidDomain(string? domain) =>
    new(EntraTenantLookupOutcome.InvalidDomain, Guid.Empty, domain, null, EntraIssuerParseFailure.None);

  public static EntraTenantLookupResult NetworkFailure(string domain) =>
    new(EntraTenantLookupOutcome.NetworkFailure, Guid.Empty, domain, null, EntraIssuerParseFailure.None);

  public static EntraTenantLookupResult TimedOut(string domain) =>
    new(EntraTenantLookupOutcome.Timeout, Guid.Empty, domain, null, EntraIssuerParseFailure.None);

  public static EntraTenantLookupResult UnexpectedStatus(string domain, int statusCode) =>
    new(EntraTenantLookupOutcome.UnexpectedStatus, Guid.Empty, domain, statusCode, EntraIssuerParseFailure.None);

  public static EntraTenantLookupResult UnexpectedIssuer(string domain, EntraIssuerParseFailure entraIssuerParseFailure) =>
    new(EntraTenantLookupOutcome.UnexpectedIssuer, Guid.Empty, domain, null, entraIssuerParseFailure);
}
