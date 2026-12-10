#region Purpose
// Internal JSON shapes the agent identity client sends to and reads from the four ceremony routes.
#endregion

#region Design
// Mirror the server contracts' public JSON (camelCase through AgentIdentityClient's serializer
// options). Complete register sends nickname: the server renamed label to nickname, and an
// unknown label field would be dropped without an error. principalId stays a string so the client
// needs no typed-id converter.
#endregion

namespace TimeWarp.Identity;

internal sealed class AgentChallengeWire
{
  public string Challenge { get; set; } = string.Empty;
}

internal sealed class AgentRegisterRequestWire
{
  public string PublicKey { get; set; } = string.Empty;

  public string Challenge { get; set; } = string.Empty;

  public string Signature { get; set; } = string.Empty;

  public string? Nickname { get; set; }
}

internal sealed class AgentRegisterResponseWire
{
  public string PrincipalId { get; set; } = string.Empty;

  public string KeyId { get; set; } = string.Empty;
}

internal sealed class AgentTokenRequestWire
{
  public string KeyId { get; set; } = string.Empty;

  public string Challenge { get; set; } = string.Empty;

  public string Signature { get; set; } = string.Empty;

  public List<string> Scopes { get; set; } = [];
}

internal sealed class AgentTokenResponseWire
{
  public string AccessToken { get; set; } = string.Empty;

  public string TokenType { get; set; } = string.Empty;

  public int ExpiresInSeconds { get; set; }

  public List<string> Scopes { get; set; } = [];

  public string PrincipalId { get; set; } = string.Empty;
}
