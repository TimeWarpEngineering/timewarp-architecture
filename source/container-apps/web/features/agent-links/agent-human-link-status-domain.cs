#region Purpose
// Lifecycle of an optional Agent ↔ Human link: pending until the human approves or denies; an
// approved link can later be revoked by that human.
#endregion

#region Design
// Reserved zero (None) so default/missing values fail closed at domain entry. Paid service
// (metered capability / x402) never consults this status — locked 104 decision 3. Revoked (task
// 603) is terminal like Denied: the pair may be requested again as a new link.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks.Domain;

public enum AgentHumanLinkStatus
{
  None = 0,
  Pending = 1,
  Approved = 2,
  Denied = 3,
  Revoked = 4
}
