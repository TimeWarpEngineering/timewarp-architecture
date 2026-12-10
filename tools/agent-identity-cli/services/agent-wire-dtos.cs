#region Purpose
// CLI-local camelCase wire DTOs for the agent whoami and metered capability calls (no web-contracts ref).
#endregion
#region Design
// Mirrors the public JSON shapes of GetAgentIdentity and the metered capability. The register and
// token ceremony shapes live in TimeWarp.Identity (AgentIdentityClient). principalId/keyId stay strings (typed-id STJ
// converters not required for this thin client). Kind/TrustTier use the Identity
// enums; CliJson registers JsonStringEnumConverter so wire values are PascalCase
// strings ("Agent", "Keyed"), not integers — matching ContractSerializationDefaults.
#endregion

namespace AgentIdentityCli.Services;

internal sealed class WhoAmIResponse
{
  public string PrincipalId { get; set; } = string.Empty;
  public PrincipalKind PrincipalKind { get; set; }
  public TrustTier TrustTier { get; set; }
  public List<string> Scopes { get; set; } = [];
}

internal sealed class MeteredCapabilityWireResponse
{
  public string Message { get; set; } = string.Empty;
  public decimal BalanceAfter { get; set; }
  public string FundingSource { get; set; } = string.Empty;
}
