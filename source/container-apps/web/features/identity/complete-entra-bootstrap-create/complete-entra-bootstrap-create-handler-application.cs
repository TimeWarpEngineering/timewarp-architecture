#region Purpose
// Consumes parked Entra claims and mints a new principal (original bootstrap create).
#endregion

#region Design
// Consume the park first (single-use). CompleteBootstrapCreateAsync is the same mint path
// ProcessAsync used to run inline. Issues identity-session and clears the choice cookie.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

using static TimeWarp.Architecture.Features.Identity.CompleteEntraBootstrapCreate;

public sealed partial class CompleteEntraBootstrapCreate
{
  public class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly IParkedEntraClaimsStore ParkedEntraClaimsStore;
    private readonly EntraTicketProcessor EntraTicketProcessor;
    private readonly IBrowserSessionService BrowserSessionService;
    private readonly IEntraChoiceTicketAccessor EntraChoiceTicketAccessor;

    public Handler(
      IParkedEntraClaimsStore parkedEntraClaimsStore,
      EntraTicketProcessor entraTicketProcessor,
      IBrowserSessionService browserSessionService,
      IEntraChoiceTicketAccessor entraChoiceTicketAccessor)
    {
      ParkedEntraClaimsStore = parkedEntraClaimsStore;
      EntraTicketProcessor = entraTicketProcessor;
      BrowserSessionService = browserSessionService;
      EntraChoiceTicketAccessor = entraChoiceTicketAccessor;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(Command command, CancellationToken cancellationToken)
    {
      if (!EntraChoiceTicketAccessor.TryReadParkId(out string parkId)
        || !ParkedEntraClaimsStore.TryConsume(parkId, out ParkedEntraClaims? parkedEntraClaims)
        || parkedEntraClaims is not { CallerPrincipalId: null })
      {
        return IdentityProblems.EntraChoiceExpired();
      }

      EntraChoiceTicketAccessor.Clear();
      OneOf<PrincipalId, SharedProblemDetails> created =
        await EntraTicketProcessor.CompleteBootstrapCreateAsync(parkedEntraClaims.EntraIdTokenClaims, cancellationToken);
      if (created.IsT1)
      {
        return created.AsT1;
      }

      await EntraTicketProcessor.FillDomainAsync(parkedEntraClaims.EntraIdTokenClaims, cancellationToken);
      await BrowserSessionService.IssueAsync(created.AsT0, parkedEntraClaims.EntraIdTokenClaims.DisplayName, cancellationToken);
      return new Response(created.AsT0, parkedEntraClaims.Destination);
    }
  }
}
