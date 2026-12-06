#region Purpose
// Resolves feedback owners' display names for admin views, gated on admin.profiles.read.
#endregion

#region Design
// Task 336. Feedback reaches profiles only through the platform port IProfileDirectory
// (TWA0009), in one FindManyAsync batch over the distinct owner ids of a page or an item;
// never per row. The caller's admin.profiles.read is checked through IPermissionEvaluator
// under the scheme that authenticated this request (task 378 review M1).
// IAgentPermissionScopeSource returns the token scopes when the caller is that agent
// principal, and null for a human session. An agent-token caller is evaluated on the
// agent-token scheme only, so a human role that holds admin.profiles.read does not name
// owners for a feedback:read token. A human session is evaluated on the identity-session
// and mock-identity-session schemes, which expand roles the same way. Without the
// permission (or without a caller) the directory is not asked at all and the result is
// empty, so no PII is read or returned. A missing profile row is simply absent from the
// result. Only the display name is exposed; the email stays on the principal detail page
// (task 328), which the owner cell links to. Scoped: one instance per request, and the
// permission answer is cached for that request.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Application;

public sealed class FeedbackOwnerNames
{
  private static readonly IReadOnlyDictionary<PrincipalId, string> None = new Dictionary<PrincipalId, string>();

  private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
  private readonly IPermissionEvaluator PermissionEvaluator;
  private readonly IProfileDirectory ProfileDirectory;
  private readonly IAgentPermissionScopeSource AgentPermissionScopeSource;
  private bool? CanReadProfiles;

  public FeedbackOwnerNames(
    ICurrentPrincipalAccessor currentPrincipalAccessor,
    IPermissionEvaluator permissionEvaluator,
    IProfileDirectory profileDirectory,
    IAgentPermissionScopeSource agentPermissionScopeSource)
  {
    CurrentPrincipalAccessor = currentPrincipalAccessor;
    PermissionEvaluator = permissionEvaluator;
    ProfileDirectory = profileDirectory;
    AgentPermissionScopeSource = agentPermissionScopeSource;
  }

  public async Task<IReadOnlyDictionary<PrincipalId, string>> FindManyAsync(
    IEnumerable<PrincipalId> ownerPrincipalIds,
    CancellationToken cancellationToken)
  {
    PrincipalId[] distinct = [.. ownerPrincipalIds.Where(static principalId => !principalId.IsEmpty).Distinct()];
    if (distinct.Length == 0 || !await CanReadProfilesAsync(cancellationToken).ConfigureAwait(false))
    {
      return None;
    }

    IReadOnlyDictionary<PrincipalId, ProfileDirectoryEntry> profiles = await ProfileDirectory
      .FindManyAsync(distinct, cancellationToken)
      .ConfigureAwait(false);
    return profiles.ToDictionary(static pair => pair.Key, static pair => pair.Value.DisplayName);
  }

  public async Task<string?> FindAsync(PrincipalId ownerPrincipalId, CancellationToken cancellationToken)
  {
    IReadOnlyDictionary<PrincipalId, string> names = await FindManyAsync([ownerPrincipalId], cancellationToken)
      .ConfigureAwait(false);
    return names.TryGetValue(ownerPrincipalId, out string? name) ? name : null;
  }

  private async Task<bool> CanReadProfilesAsync(CancellationToken cancellationToken)
  {
    if (CanReadProfiles is { } cached)
    {
      return cached;
    }

    PrincipalId? callerPrincipalId = await CurrentPrincipalAccessor
      .GetCurrentPrincipalIdAsync(cancellationToken)
      .ConfigureAwait(false);
    if (callerPrincipalId is null)
    {
      CanReadProfiles = false;
      return false;
    }

    if (AgentPermissionScopeSource.GetHeldScopesFor(callerPrincipalId.Value) is not null)
    {
      CanReadProfiles = await PermissionEvaluator
        .HasPermissionAsync(
          callerPrincipalId.Value,
          AuthenticationSchemeNames.AgentToken,
          PermissionIds.AdminProfilesRead,
          cancellationToken)
        .ConfigureAwait(false);
      return CanReadProfiles.Value;
    }

    CanReadProfiles = await PermissionEvaluator
        .HasPermissionAsync(
          callerPrincipalId.Value,
          AuthenticationSchemeNames.IdentitySession,
          PermissionIds.AdminProfilesRead,
          cancellationToken)
        .ConfigureAwait(false)
      || await PermissionEvaluator
        .HasPermissionAsync(
          callerPrincipalId.Value,
          AuthenticationSchemeNames.MockIdentitySession,
          PermissionIds.AdminProfilesRead,
          cancellationToken)
        .ConfigureAwait(false);
    return CanReadProfiles.Value;
  }
}
