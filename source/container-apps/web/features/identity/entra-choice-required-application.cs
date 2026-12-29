#region Purpose
// Park validated claims for bootstrap or explicit confirmation of a merge with the proved owner.
#endregion

#region Design
// ProcessAsync used to mint a principal on unknown-handle bootstrap. That silently forked
// passkey accounts. Returning this instead of PrincipalId tells EntraTicketHttp to park the
// validated claims and redirect to /Login/Microsoft365/Choose. Create and already-have
// complete the parked ticket; the processor never creates a principal on this path.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public readonly record struct EntraChoiceRequired(PrincipalId? OwnerPrincipalId = null);
