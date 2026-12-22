#region Purpose
// Named JSON objects for the agent CLI --json lines.
#endregion

#region Design
// Anonymous types cannot be listed on a JsonSerializerContext. These types keep the
// camelCase shapes the commands already print: {keyId, publicKey}, {principalId, keyId},
// and {accessToken, tokenType, expiresInSeconds, scopes, principalId}.
#endregion

namespace AgentIdentityCli.Services;

internal sealed class KeyIdJson
{
  public required string KeyId { get; init; }

  public required string PublicKey { get; init; }
}

internal sealed class RegistrationJson
{
  public required string PrincipalId { get; init; }

  public required string KeyId { get; init; }
}

internal sealed class TokenJson
{
  public required string AccessToken { get; init; }

  public required string TokenType { get; init; }

  public required int ExpiresInSeconds { get; init; }

  public required IReadOnlyList<string> Scopes { get; init; }

  public required string PrincipalId { get; init; }
}
