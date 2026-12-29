#region Purpose
// Peeks parked Entra bootstrap claims for the choose page without consuming them.
#endregion

#region Design
// TryGet (not TryConsume) so rendering the page does not burn the ticket. Missing/expired
// cookie or park returns Valid=false so the SPA can show "session expired".
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

using static TimeWarp.Architecture.Features.Identity.GetEntraBootstrapChoice;

public sealed partial class GetEntraBootstrapChoice
{
  public class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly IParkedEntraClaimsStore ParkedEntraClaimsStore;
    private readonly IEntraChoiceTicketAccessor EntraChoiceTicketAccessor;

    public Handler(IParkedEntraClaimsStore parkedEntraClaimsStore, IEntraChoiceTicketAccessor entraChoiceTicketAccessor)
    {
      ParkedEntraClaimsStore = parkedEntraClaimsStore;
      EntraChoiceTicketAccessor = entraChoiceTicketAccessor;
    }

    public ValueTask<OneOf<Response, SharedProblemDetails>> Handle(Query query, CancellationToken cancellationToken)
    {
      if (!EntraChoiceTicketAccessor.TryReadParkId(out string parkId)
        || !ParkedEntraClaimsStore.TryGet(parkId, out ParkedEntraClaims? parkedEntraClaims)
        || parkedEntraClaims is not { CallerPrincipalId: null })
      {
        return ValueTask.FromResult<OneOf<Response, SharedProblemDetails>>(new Response(valid: false, "/"));
      }

      return ValueTask.FromResult<OneOf<Response, SharedProblemDetails>>(new Response(valid: true, parkedEntraClaims.Destination));
    }
  }
}
