#region Purpose
// Domain aggregate for an optional Agent ↔ Human link the human must approve.
#endregion

#region Design
// Product slice (task 205), not TimeWarp.Identity: the identity kernel stays principals,
// credentials, sessions, and tokens. A link is higher-level product — agents may pay and
// call without a human (locked 104 decision 3). Create starts Pending; Approve/Deny move it
// out of Pending. Revoke (task 603) is the only transition out of Approved and stamps RevokedAt;
// DecidedAt keeps the approval time. Denied and Revoked are terminal. Agent and human
// PrincipalIds are immutable after Create and must be distinct non-empty ids.
// Grant (task 409): what the agent may do for the human. No grant (the default) delegates
// nothing. GrantsAllPermissions is "everything I can do"; otherwise GrantedPermissionIds is the
// chosen set. GrantExpiresAt is optional and must be in the future when set. Only an approved
// link carries a grant; Revoke clears it, so revoking ends the delegation at once. The domain
// checks shape only (no blank or duplicate ids); which ids are known and delegable is the
// handler's check against PermissionIds and DelegationRules, which web-domain does not reference.
// IsDelegationActive is the single liveness rule used at token issuance and on every request.
// LastDelegatedUseAt is advisory (the host coalesces writes) and never gates anything.
// The generators do not emit a jsonb list, a column default, or a filtered unique index, so
// those mappings stay hand-written until the generators support them.
// Behavior stays hand-written beside any model.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks.Domain;

public sealed class AgentHumanLink : Entity<AgentHumanLinkId>, IAggregateRoot
{
  private AgentHumanLink(
    [TypeStemIdentifier("EF Core binds this constructor parameter to Entity<TId>.Id by name")] AgentHumanLinkId id,
    PrincipalId agentPrincipalId,
    PrincipalId humanPrincipalId,
    AgentHumanLinkStatus agentHumanLinkStatus,
    DateTimeOffset createdAt,
    DateTimeOffset? decidedAt,
    DateTimeOffset? revokedAt,
    bool grantsAllPermissions,
    IReadOnlyList<string> grantedPermissionIds,
    DateTimeOffset? grantExpiresAt,
    DateTimeOffset? lastDelegatedUseAt)
    : base(id)
  {
    AgentPrincipalId = agentPrincipalId;
    HumanPrincipalId = humanPrincipalId;
    AgentHumanLinkStatus = agentHumanLinkStatus;
    CreatedAt = createdAt;
    DecidedAt = decidedAt;
    RevokedAt = revokedAt;
    GrantsAllPermissions = grantsAllPermissions;
    GrantedPermissionIds = grantedPermissionIds;
    GrantExpiresAt = grantExpiresAt;
    LastDelegatedUseAt = lastDelegatedUseAt;
  }

  public PrincipalId AgentPrincipalId { get; }
  public PrincipalId HumanPrincipalId { get; }
  public AgentHumanLinkStatus AgentHumanLinkStatus { get; private set; }
  public DateTimeOffset CreatedAt { get; }
  public DateTimeOffset? DecidedAt { get; private set; }
  public DateTimeOffset? RevokedAt { get; private set; }
  public bool GrantsAllPermissions { get; private set; }
  public IReadOnlyList<string> GrantedPermissionIds { get; private set; }
  public DateTimeOffset? GrantExpiresAt { get; private set; }
  public DateTimeOffset? LastDelegatedUseAt { get; private set; }

  public bool HasGrant => GrantsAllPermissions || GrantedPermissionIds.Count > 0;

  public bool IsDelegationActive(DateTimeOffset now) =>
    AgentHumanLinkStatus == AgentHumanLinkStatus.Approved
    && HasGrant
    && (GrantExpiresAt is null || GrantExpiresAt > now);

  public static AgentHumanLink Create(PrincipalId agentPrincipalId, PrincipalId humanPrincipalId)
  {
    if (agentPrincipalId.IsEmpty)
    {
      throw new ArgumentException("AgentPrincipalId must be non-empty.", nameof(agentPrincipalId));
    }

    if (humanPrincipalId.IsEmpty)
    {
      throw new ArgumentException("HumanPrincipalId must be non-empty.", nameof(humanPrincipalId));
    }

    if (agentPrincipalId == humanPrincipalId)
    {
      throw new ArgumentException("Agent and human principal ids must differ.", nameof(humanPrincipalId));
    }

    return new AgentHumanLink(
      AgentHumanLinkId.New(),
      agentPrincipalId,
      humanPrincipalId,
      AgentHumanLinkStatus.Pending,
      DateTimeOffset.UtcNow,
      decidedAt: null,
      revokedAt: null,
      grantsAllPermissions: false,
      grantedPermissionIds: [],
      grantExpiresAt: null,
      lastDelegatedUseAt: null);
  }

  public void Approve()
  {
    EnsurePending();
    AgentHumanLinkStatus = AgentHumanLinkStatus.Approved;
    DecidedAt = DateTimeOffset.UtcNow;
  }

  public void Deny()
  {
    EnsurePending();
    AgentHumanLinkStatus = AgentHumanLinkStatus.Denied;
    DecidedAt = DateTimeOffset.UtcNow;
  }

  public void Revoke()
  {
    if (AgentHumanLinkStatus != AgentHumanLinkStatus.Approved)
    {
      throw new InvalidOperationException($"Link '{Id}' is {AgentHumanLinkStatus}; only an approved link can be revoked.");
    }

    AgentHumanLinkStatus = AgentHumanLinkStatus.Revoked;
    RevokedAt = DateTimeOffset.UtcNow;
    ClearGrantValues();
  }

  public void SetGrant(
    bool grantsAllPermissions,
    IReadOnlyCollection<string> grantedPermissionIds,
    DateTimeOffset? grantExpiresAt,
    DateTimeOffset now)
  {
    ArgumentNullException.ThrowIfNull(grantedPermissionIds);
    if (AgentHumanLinkStatus != AgentHumanLinkStatus.Approved)
    {
      throw new InvalidOperationException($"Link '{Id}' is {AgentHumanLinkStatus}; only an approved link carries a grant.");
    }

    if (grantedPermissionIds.Any(string.IsNullOrWhiteSpace))
    {
      throw new ArgumentException("Granted permission ids must be non-blank.", nameof(grantedPermissionIds));
    }

    if (grantsAllPermissions && grantedPermissionIds.Count > 0)
    {
      throw new ArgumentException("A grant of all permissions names no individual permissions.", nameof(grantedPermissionIds));
    }

    if (grantExpiresAt is { } expiresAt && expiresAt <= now)
    {
      throw new ArgumentException("A grant expiry must be in the future.", nameof(grantExpiresAt));
    }

    if (!grantsAllPermissions && grantedPermissionIds.Count == 0)
    {
      ClearGrantValues();
      return;
    }

    GrantsAllPermissions = grantsAllPermissions;
    GrantedPermissionIds = [.. grantedPermissionIds.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
    GrantExpiresAt = grantExpiresAt;
  }

  public void ClearGrant()
  {
    if (AgentHumanLinkStatus != AgentHumanLinkStatus.Approved)
    {
      throw new InvalidOperationException($"Link '{Id}' is {AgentHumanLinkStatus}; only an approved link carries a grant.");
    }

    ClearGrantValues();
  }

  public void RecordDelegatedUse(DateTimeOffset at)
  {
    if (LastDelegatedUseAt is null || at > LastDelegatedUseAt)
    {
      LastDelegatedUseAt = at;
    }
  }

  private void ClearGrantValues()
  {
    GrantsAllPermissions = false;
    GrantedPermissionIds = [];
    GrantExpiresAt = null;
  }

  private void EnsurePending()
  {
    if (AgentHumanLinkStatus != AgentHumanLinkStatus.Pending)
    {
      throw new InvalidOperationException($"Link '{Id}' is {AgentHumanLinkStatus} and cannot be decided again.");
    }
  }

  private sealed class Invariants : AbstractValidator<AgentHumanLink>
  {
    public Invariants()
    {
      RuleFor(link => link.AgentPrincipalId).NotEmpty();
      RuleFor(link => link.HumanPrincipalId).NotEmpty();
      RuleFor(link => link.AgentHumanLinkStatus).IsInEnum().NotEqual(AgentHumanLinkStatus.None);
      RuleFor(link => link.HumanPrincipalId)
        .Must((link, humanId) => humanId != link.AgentPrincipalId);
      RuleFor(link => link.RevokedAt)
        .NotNull()
        .When(link => link.AgentHumanLinkStatus == AgentHumanLinkStatus.Revoked);
      RuleFor(link => link.HasGrant)
        .Equal(false)
        .When(link => link.AgentHumanLinkStatus != AgentHumanLinkStatus.Approved);
      RuleFor(link => link.GrantedPermissionIds)
        .Empty()
        .When(link => link.GrantsAllPermissions);
    }
  }
}
