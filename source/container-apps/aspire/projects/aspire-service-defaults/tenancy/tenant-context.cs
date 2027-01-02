#region Purpose
// Holds one authorized organization per request or background scope.
#endregion

#region Design
// A document identifies a brand, never a membership. Only the authenticated handler
// can distinguish an unbound grant from a session with no grant.
#endregion

namespace TimeWarp.Architecture;

public sealed class TenantContext
{
  private OrganizationId? BoundOrganizationId;
  private bool GrantPresented;

  public OrganizationId OrganizationId => BoundOrganizationId
    ?? throw new InvalidOperationException("An authorized organization is required.");

  public void BindGrant(OrganizationId? organizationId)
  {
    GrantPresented = true;
    BoundOrganizationId = organizationId?.IsEmpty == true ? null : organizationId;
  }

  public void BindBackground(TenantPayload tenantPayload)
  {
    ArgumentNullException.ThrowIfNull(tenantPayload);
    if (GrantPresented || BoundOrganizationId.HasValue || tenantPayload.OrganizationId.IsEmpty)
    {
      throw new InvalidOperationException("A fresh scope and a nonempty organization are required.");
    }

    BoundOrganizationId = tenantPayload.OrganizationId;
  }

  internal async ValueTask<bool> AuthorizeAsync
  (
    Microsoft.AspNetCore.Http.HttpContext httpContext,
    ITenantMembership tenantMembership
  )
  {
    Microsoft.Extensions.Primitives.StringValues organizationStringValues = httpContext.Request.Headers["X-Organization-Id"];
    bool supplied = OrganizationId.TryParse(organizationStringValues.ToString(), null, out OrganizationId organizationId) && organizationStringValues.Count == 1;
    if (GrantPresented)
    {
      return BoundOrganizationId.HasValue && (organizationStringValues.Count == 0 || (supplied && organizationId == BoundOrganizationId));
    }

    if (!supplied || httpContext.User.Identity?.IsAuthenticated != true
      || !PrincipalId.TryParse(httpContext.User.FindFirst("timewarp:principal_id")?.Value, null, out PrincipalId principalId)
      || !await tenantMembership.ContainsAsync(principalId, organizationId, httpContext.RequestAborted).ConfigureAwait(false))
    {
      return false;
    }

    BoundOrganizationId = organizationId;
    return true;
  }
}

public sealed record TenantPayload(OrganizationId OrganizationId);

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class TenantEndpointAttribute : Attribute;

public interface ITenantMembership
{
  ValueTask<bool> ContainsAsync(PrincipalId principalId, OrganizationId organizationId, CancellationToken cancellationToken);
}

public interface ITenantDirectory
{
  ValueTask<OrganizationId?> FindSlugAsync(string slug, CancellationToken cancellationToken);
  ValueTask<OrganizationId?> FindVerifiedHostAsync(string host, CancellationToken cancellationToken);
}

internal sealed class EmptyTenantDirectory : ITenantMembership, ITenantDirectory
{
  public ValueTask<bool> ContainsAsync(PrincipalId principalId, OrganizationId organizationId, CancellationToken cancellationToken) => new(false);
  public ValueTask<OrganizationId?> FindSlugAsync(string slug, CancellationToken cancellationToken) => default;
  public ValueTask<OrganizationId?> FindVerifiedHostAsync(string host, CancellationToken cancellationToken) => default;
}
