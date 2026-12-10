#region Purpose
// A bearer token issued by the agent token ceremony, with its lifetime, scopes, and principal.
#endregion

#region Design
// A class, not a record: a record's generated ToString would print AccessToken into any log that
// formats this value. ExpiresInSeconds is the server's lifetime as returned; there is no refresh
// token, so a caller that needs a new token runs IssueTokenAsync again.
#endregion

namespace TimeWarp.Identity;

public sealed class AgentAccessToken
{
  public AgentAccessToken(string accessToken, string tokenType, int expiresInSeconds, IReadOnlyList<string> scopes, string principalId)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);
    ArgumentNullException.ThrowIfNull(scopes);

    AccessToken = accessToken;
    TokenType = tokenType;
    ExpiresInSeconds = expiresInSeconds;
    Scopes = scopes;
    PrincipalId = principalId;
  }

  public string AccessToken { get; }

  public string TokenType { get; }

  public int ExpiresInSeconds { get; }

  public IReadOnlyList<string> Scopes { get; }

  public string PrincipalId { get; }
}
