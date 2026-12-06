#region Purpose
// Shared Authentication:* config keys and fail-closed gates for mock auth.
// Lives in Web.Spa so template sourceName rewrite keeps SPA + web-server (which ProjectReferences
// Web.Spa) aligned without a Foundation package version race.
#endregion

#region Design
// Fail-closed mock: Development/Testing AND Authentication:UseMock=true. Production never
// activates mock when the flag is set. Absent flags default false.
// Microsoft 365 scheme registration is Authentication:Entra:ClientId, not a key on this type.
// SPA session is always identity-session when not mock (no WASM MSAL). Callers pass raw config
// strings so this type has no IConfiguration dependency.
// IsMockAuthActive: Fail-closed activation: environment allow-list AND UseMock flag value true/1.
#endregion

namespace TimeWarp.Architecture.Services;

public static class MockAuthenticationDefaults
{
  public const string UseMockKey = "Authentication:UseMock";

  public const string MockPrincipalIdHeader = "X-TimeWarp-Mock-Principal-Id";

  public static bool IsMockEnvironmentAllowed(string? environmentName)
  {
    if (string.IsNullOrEmpty(environmentName))
      return false;

    return string.Equals(environmentName, "Development", StringComparison.OrdinalIgnoreCase)
      || string.Equals(environmentName, "Testing", StringComparison.OrdinalIgnoreCase);
  }

  public static bool IsMockAuthActive(string? environmentName, string? useMockConfigurationValue)
  {
    if (!IsMockEnvironmentAllowed(environmentName))
      return false;

    return IsTruthy(useMockConfigurationValue);
  }

  private static bool IsTruthy(string? configurationValue)
  {
    if (string.IsNullOrEmpty(configurationValue))
      return false;

    return string.Equals(configurationValue, "true", StringComparison.OrdinalIgnoreCase)
      || string.Equals(configurationValue, "1", StringComparison.OrdinalIgnoreCase);
  }
}
