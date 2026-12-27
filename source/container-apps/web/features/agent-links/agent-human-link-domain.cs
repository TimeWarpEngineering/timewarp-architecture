#region Purpose
// Domain aggregate for an optional Agent ↔ Human link the human must approve.
#endregion

#region Design
// AgentHumanLinksModel supplies the structure. The link belongs to the product because
// agents can operate independently of humans. Create starts Pending. Approve and Deny
// decide a request. Only Revoke can end an approval and it preserves DecidedAt.
// Denied and Revoked are terminal. Only a merge changes the human on an open link.
// Snapshot copies the permission list so callers cannot mutate the in-memory store through a read.
// ApplyUpdate ignores status changes except Pending to Approved or Denied and Approved to Revoked.
// Grant replay (task 409): on an approved row ApplyUpdate copies the caller's grant with SetGrant or
// ClearGrant. The handler already validated the expiry against the clock, so the replay passes
// DateTimeOffset.MinValue as "now" and a request that crosses the expiry instant still saves.
// An approved link can delegate all permissions or a selected set. Revoke clears the grant.
// The handler checks which ids are known and delegable against PermissionIds and DelegationRules.
// IsDelegationActive is the single liveness rule used at token issuance and on every request.
// LastDelegatedUseAt is advisory (the host coalesces writes) and never gates anything.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks.Domain;

public sealed partial class AgentHumanLink
{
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

  public AgentHumanLink Snapshot() =>
    new(Id, AgentPrincipalId, HumanPrincipalId, AgentHumanLinkStatus, CreatedAt, DecidedAt, RevokedAt,
      GrantsAllPermissions, [.. GrantedPermissionIds], GrantExpiresAt, LastDelegatedUseAt);

  public void ApplyUpdate(AgentHumanLink agentHumanLink)
  {
    ArgumentNullException.ThrowIfNull(agentHumanLink);
    if (agentHumanLink.Id != Id)
    {
      throw new InvalidOperationException("An update must belong to the same link.");
    }

    if (HumanPrincipalId != agentHumanLink.HumanPrincipalId)
    {
      TransferTo(agentHumanLink.HumanPrincipalId);
    }

    if (AgentHumanLinkStatus == AgentHumanLinkStatus.Pending && agentHumanLink.AgentHumanLinkStatus == AgentHumanLinkStatus.Approved)
    {
      Approve();
    }
    else if (AgentHumanLinkStatus == AgentHumanLinkStatus.Pending && agentHumanLink.AgentHumanLinkStatus == AgentHumanLinkStatus.Denied)
    {
      Deny();
    }
    else if (AgentHumanLinkStatus == AgentHumanLinkStatus.Approved && agentHumanLink.AgentHumanLinkStatus == AgentHumanLinkStatus.Revoked)
    {
      Revoke();
    }

    if (AgentHumanLinkStatus == AgentHumanLinkStatus.Approved)
    {
      if (!agentHumanLink.HasGrant)
      {
        ClearGrant();
      }
      else
      {
        SetGrant(
          agentHumanLink.GrantsAllPermissions,
          [.. agentHumanLink.GrantedPermissionIds],
          agentHumanLink.GrantExpiresAt,
          DateTimeOffset.MinValue);
      }
    }

    if (agentHumanLink.LastDelegatedUseAt is { } lastDelegatedUseAt)
    {
      RecordDelegatedUse(lastDelegatedUseAt);
    }
  }

  public void TransferTo(PrincipalId humanPrincipalId)
  {
    if (humanPrincipalId.IsEmpty || humanPrincipalId == AgentPrincipalId
      || AgentHumanLinkStatus is not (AgentHumanLinkStatus.Pending or AgentHumanLinkStatus.Approved))
    {
      throw new InvalidOperationException("Only an open link can transfer to another human.");
    }

    HumanPrincipalId = humanPrincipalId;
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
      RuleFor(agentHumanLink => agentHumanLink.AgentPrincipalId).NotEmpty();
      RuleFor(agentHumanLink => agentHumanLink.HumanPrincipalId).NotEmpty();
      RuleFor(agentHumanLink => agentHumanLink.AgentHumanLinkStatus).IsInEnum().NotEqual(AgentHumanLinkStatus.None);
      RuleFor(agentHumanLink => agentHumanLink.HumanPrincipalId)
        .Must((agentHumanLink, principalId) => principalId != agentHumanLink.AgentPrincipalId);
      RuleFor(agentHumanLink => agentHumanLink.RevokedAt)
        .NotNull()
        .When(agentHumanLink => agentHumanLink.AgentHumanLinkStatus == AgentHumanLinkStatus.Revoked);
      RuleFor(agentHumanLink => agentHumanLink.HasGrant)
        .Equal(false)
        .When(agentHumanLink => agentHumanLink.AgentHumanLinkStatus != AgentHumanLinkStatus.Approved);
      RuleFor(agentHumanLink => agentHumanLink.GrantedPermissionIds)
        .Empty()
        .When(agentHumanLink => agentHumanLink.GrantsAllPermissions);
    }
  }
}
