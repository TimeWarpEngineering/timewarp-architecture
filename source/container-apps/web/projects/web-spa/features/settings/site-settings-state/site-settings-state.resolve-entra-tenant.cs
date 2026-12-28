#region Purpose
// ResolveEntraTenant: ask the server for a tenant id and record it for the page to apply.
#endregion

#region Design
// The server resolves the id. This handler never parses an issuer and never edits the
// authentication command. An invalid domain skips the HTTP call and sets
// AcceptedTenantsMessage. The field owns lookup errors, without a duplicate shell notification.
// Success stores ResolvedTenant and clears the message. TenantLookupCount advances on every
// completed attempt, including a skipped call, so the page can tell a new result from the
// previous one. The page merges the tenant into Command.EntraAcceptedTenants. No success
// toast: the new row is the confirmation.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

using static ResolveEntraTenant;

partial class SiteSettingsState
{
  public static class ResolveEntraTenantActionSet
  {
    [CatalogAction
    (
      Description = "Look up an organization by domain or id.",
      Permissions = [PermissionIds.SettingsWrite],
      Visibility = ActionVisibility.Agent
    )]
    [TrackAction]
    public sealed class Action : IBaseAction
    {
      public Action(string domain)
      {
        Domain = domain;
      }

      public string Domain { get; }
    }

    internal sealed class Handler : ApiHandler<Action, Query, Response>
    {
      public Handler
      (
        IStore store,
        IWebServerApiService webServerApiService,
        ILogger<Handler> logger,
        IPublisher<ClientPipeline> publisher
      ) : base(store, webServerApiService, logger, publisher)
      {
      }

      protected override Task<Query?> GetRequest(Action action, CancellationToken cancellationToken)
      {
        if (Guid.TryParse(action.Domain, out Guid id) && id != Guid.Empty)
        {
          return Task.FromResult<Query?>(new Query { Domain = id.ToString("D") });
        }

        if (!EntraTenantIds.TryNormalizeDomain(action.Domain, out string? domain) || domain is null)
        {
          string shown = action.Domain?.Trim() ?? "";
          RecordLookup
          (
            entraAcceptedTenant: null,
            message: shown.Length == 0
              ? "Enter a domain name."
              : $"'{shown}' is not a domain name."
          );
          return Task.FromResult<Query?>(null);
        }

        return Task.FromResult<Query?>(new Query { Domain = domain });
      }

      protected override Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        RecordLookup(new EntraAcceptedTenant(response.TenantId, response.Domain) { DisplayName = response.DisplayName }, message: null);
        return Task.CompletedTask;
      }

      protected override Task HandleFileResponse(FileResponse fileResponse, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

      protected override Task HandleError(SharedProblemDetails problem, CancellationToken cancellationToken)
      {
        string? message = problem.Status == 404 ? "No organization was found for this domain."
          : string.IsNullOrWhiteSpace(problem.Detail)
          ? problem.Title
          : $"{problem.Title}. {problem.Detail}";
        RecordLookup(entraAcceptedTenant: null, message);
        return Task.CompletedTask;
      }

      private void RecordLookup(EntraAcceptedTenant? entraAcceptedTenant, string? message)
      {
        SiteSettingsState.ResolvedEntraAcceptedTenant = entraAcceptedTenant;
        SiteSettingsState.AcceptedTenantsMessage = message;
        SiteSettingsState.TenantLookupCount++;
      }
    }
  }
}
