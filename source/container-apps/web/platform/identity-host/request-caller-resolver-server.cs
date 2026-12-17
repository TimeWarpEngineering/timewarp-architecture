#region Purpose
// One reading of "who is calling" from a request's ClaimsPrincipal: the subject, the actor, the
// delegation id, and the scheme, or nothing when the request's identities disagree.
#endregion

#region Design
// Task 409. The authorization middleware merges one ClaimsIdentity per successful scheme onto
// HttpContext.User. ClaimsPrincipal.FindFirstValue would read whichever identity came first, so
// a delegated bearer (agent A for human H) next to another principal's cookie could resolve to
// either. This resolver reads each authenticated identity on its own: principal-id is the actor;
// the subject is SubjectPrincipalIdClaimType when present, else the actor; DelegationIdClaimType
// marks a delegated identity. It returns a caller only when every identity that names a principal
// agrees on (subject, actor, delegation). Any disagreement returns null: fail closed.
// A subject claim without a delegation id (or the reverse) is malformed and the identity is
// treated as naming no principal. Only AgentTokenAuthenticationHandler writes these claims.
// Identities with no principal-id claim (an external sign-in identity) are ignored, as before.
// Consumers: HttpCurrentPrincipalAccessor, AgentCallerContext, PermissionRequirementHandler.
#endregion

namespace TimeWarp.Architecture.Services;

internal sealed record ResolvedRequestCaller(CurrentCaller CurrentCaller, string? AuthenticationScheme);

internal static class RequestCallerResolver
{
  public static ResolvedRequestCaller? Resolve(ClaimsPrincipal? claimsPrincipal)
  {
    if (claimsPrincipal is null)
    {
      return null;
    }

    ResolvedRequestCaller? resolvedRequestCaller = null;
    foreach (ClaimsIdentity claimsIdentity in claimsPrincipal.Identities)
    {
      if (!claimsIdentity.IsAuthenticated)
      {
        continue;
      }

      ResolvedRequestCaller? candidateResolvedRequestCaller = FromIdentity(claimsIdentity);
      if (candidateResolvedRequestCaller is null)
      {
        continue;
      }

      if (resolvedRequestCaller is null)
      {
        resolvedRequestCaller = candidateResolvedRequestCaller;
      }
      else if (resolvedRequestCaller.CurrentCaller != candidateResolvedRequestCaller.CurrentCaller)
      {
        return null;
      }
    }

    return resolvedRequestCaller;
  }

  private static ResolvedRequestCaller? FromIdentity(ClaimsIdentity claimsIdentity)
  {
    if (!TryReadGuid(claimsIdentity, IdentitySessionDefaults.PrincipalIdClaimType, out Guid actorGuid))
    {
      return null;
    }

    string? subjectValue = claimsIdentity.FindFirst(AgentTokenDefaults.SubjectPrincipalIdClaimType)?.Value;
    string? delegationValue = claimsIdentity.FindFirst(AgentTokenDefaults.DelegationIdClaimType)?.Value;
    var actorPrincipalId = PrincipalId.From(actorGuid);

    if (subjectValue is null && delegationValue is null)
    {
      return new ResolvedRequestCaller(
        new CurrentCaller(actorPrincipalId, actorPrincipalId, DelegationId: null),
        claimsIdentity.AuthenticationType);
    }

    if (!Guid.TryParse(subjectValue, out Guid subjectGuid) || subjectGuid == Guid.Empty
      || !Guid.TryParse(delegationValue, out Guid delegationGuid) || delegationGuid == Guid.Empty
      || subjectGuid == actorGuid)
    {
      return null;
    }

    return new ResolvedRequestCaller(
      new CurrentCaller(PrincipalId.From(subjectGuid), actorPrincipalId, DelegationId.From(delegationGuid)),
      claimsIdentity.AuthenticationType);
  }

  private static bool TryReadGuid(ClaimsIdentity claimsIdentity, string claimType, out Guid guid)
  {
    string? value = claimsIdentity.FindFirst(claimType)?.Value;
    return Guid.TryParse(value, out guid) && guid != Guid.Empty;
  }
}
