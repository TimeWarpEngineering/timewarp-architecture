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
    DateTimeOffset? revokedAt)
    : base(id)
  {
    AgentPrincipalId = agentPrincipalId;
    HumanPrincipalId = humanPrincipalId;
    AgentHumanLinkStatus = agentHumanLinkStatus;
    CreatedAt = createdAt;
    DecidedAt = decidedAt;
    RevokedAt = revokedAt;
  }

  public PrincipalId AgentPrincipalId { get; }
  public PrincipalId HumanPrincipalId { get; }
  public AgentHumanLinkStatus AgentHumanLinkStatus { get; private set; }
  public DateTimeOffset CreatedAt { get; }
  public DateTimeOffset? DecidedAt { get; private set; }
  public DateTimeOffset? RevokedAt { get; private set; }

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
      revokedAt: null);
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
    }
  }
}
