#region Purpose
// Canonical set of scope strings an agent access token can carry, and validity checking for
// caller-supplied scope lists.
#endregion

#region Design
// Plain string constants (not an enum) — scopes travel over the wire as strings in both the request
// (CompleteAgentTokenIssuance.Command.Scopes) and the response/claims, and a string is what
// RequireClaim/HasClaim compare against; an enum would need a string<->enum mapping layer for zero
// benefit. Feedback scopes are one permission each: read, note, severity, status.
// They are not admin.* and do not include a reply to the filer.
// IdentityRead is the protected endpoint (GetAgentIdentity, policy
// AgentTokenDefaults.IdentityReadPolicy) — a real, exercised scope. DemoInvoke gates the metered
// pay-for-capability demo (AgentTokenDefaults.DemoInvokePolicy); Agent_Protected_Endpoint_Tests
// still uses a token minted with ONLY demo:invoke against the identity:read-gated endpoint for a
// genuine 403 insufficient-scope case. A settle-time check may further gate demo:invoke usage by credit balance /
// Funded tier at call time, not by removing the scope from a token — recorded here, revisitable if
// that policy changes.
// CredentialManage: a DISTINCT write scope for the credential-management surface
// (list/add/revoke credentials on the caller's own principal) — deliberately NOT gated behind
// IdentityRead. IdentityRead is a read-only scope (GetAgentIdentity, a self-lookup); credential
// management is destructive (revoke can lock the principal out of authentication entirely) and
// mutates the principal's own security material (add mints new authentication material). Letting an
// identity:read-only token perform credential writes would be a privilege escalation baked into the
// scope model itself — a token minted for "let me read my own identity" would silently also be able
// to revoke every credential the principal has. One scope covers list+add+revoke rather than three
// finer-grained ones: an agent that needs to rotate its own key (add new + revoke old) needs all
// three operations together anyway, and Wave-1 has no consumer that needs, say, list-only agent
// access without add/revoke. A credential-management-scoped token CAN list; an identity:read-only
// token CANNOT (see CredentialManagementDefaults' Design region for how the policy enforces this) —
// intentional least-privilege, not an oversight.
#endregion

namespace TimeWarp.Identity;

public static class AgentScopes
{
  public const string IdentityRead = "identity:read";

  public const string DemoInvoke = "demo:invoke";

  public const string CredentialManage = "credential:manage";

  public const string FeedbackRead = "feedback:read";

  public const string FeedbackNote = "feedback:note";

  public const string FeedbackSeverity = "feedback:severity";

  public const string FeedbackStatus = "feedback:status";

  public static IReadOnlyList<string> All { get; } =
  [
    IdentityRead,
    DemoInvoke,
    CredentialManage,
    FeedbackRead,
    FeedbackNote,
    FeedbackSeverity,
    FeedbackStatus,
  ];

  public static bool IsKnown(string scope) => All.Contains(scope, StringComparer.Ordinal);
}
