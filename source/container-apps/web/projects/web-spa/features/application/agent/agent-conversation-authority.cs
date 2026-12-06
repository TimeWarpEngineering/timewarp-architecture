#region Purpose
// Decides whether a conversation credential may run one action for the current principal.
#endregion

#region Design
// An advisory client-side guardrail, not a security boundary: server [EndpointAuthorize] is.
// A null credential is allowed and means unbounded: existing sessions have no conversation
// credential and still run under the signed-in principal. When a credential is present it must be
// unexpired, the current user must carry a parseable NameIdentifier guid equal to its principal
// (fail closed: a missing user or an unparseable id is a mismatch), and it must include every
// required permission id. Listing tools does not consult this type. Both drivers call it after
// approval and before Execute. The three error strings are the parity contract: chat and WebMCP
// return the same text. IsExpired is the same expiry test the panel header uses.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public static class AgentConversationAuthority
{
  public const string ExpiredError = "This conversation's credential has expired.";

  public const string ScopeError = "This conversation's credential does not include that action.";

  public const string PrincipalError = "This conversation's credential belongs to a different account.";

  public static string? Denial
  (
    AgentConversationCredential? agentConversationCredential,
    ClaimsPrincipal? userClaimsPrincipal,
    IEnumerable<string>? requiredPermissions,
    DateTimeOffset? utcNow = null
  )
  {
    if (agentConversationCredential is null)
    {
      return null;
    }

    if (IsExpired(agentConversationCredential, utcNow ?? DateTimeOffset.UtcNow))
    {
      return ExpiredError;
    }

    string? idText = userClaimsPrincipal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    if (!PrincipalId.TryParse(idText, null, out PrincipalId currentPrincipalId) || currentPrincipalId != agentConversationCredential.PrincipalId)
    {
      return PrincipalError;
    }

    if (requiredPermissions is null)
    {
      return null;
    }

    foreach (string required in requiredPermissions)
    {
      if (string.IsNullOrEmpty(required))
      {
        continue;
      }

      bool held = false;
      foreach (string scope in agentConversationCredential.Scopes)
      {
        if (string.Equals(scope, required, StringComparison.Ordinal))
        {
          held = true;
          break;
        }
      }

      if (!held)
      {
        return ScopeError;
      }
    }

    return null;
  }

  public static bool IsExpired(AgentConversationCredential? agentConversationCredential, DateTimeOffset utcNow) =>
    agentConversationCredential is not null && agentConversationCredential.ExpiresAt <= utcNow;
}
