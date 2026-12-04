#region Purpose
// The generated @ resource types, filtered by what the signed-in user may list.
#endregion

#region Design
// Task 345. All is GeneratedResourceReferenceTypes (one entry per [ReferenceableResource]
// contract); nothing here lists types by hand. PermittedAsync checks each type's list policy
// with the SPA's IAuthorizationService, the same claim policies the palette and nav use, so a
// Member never sees an admin-only type. A type with no policy needs a signed-in user. This is
// a display filter: the list query's [EndpointAuthorize] is the boundary, and the server
// re-authorizes any action that later receives the id.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public static class ResourceReferenceRegistry
{
  public static IReadOnlyList<ResourceReferenceType> All { get; } = GeneratedResourceReferenceTypes.Create();

  public static ResourceReferenceType? Find(string? prefix)
  {
    foreach (ResourceReferenceType resourceReferenceType in All)
    {
      if (string.Equals(resourceReferenceType.Prefix, prefix, StringComparison.Ordinal))
      {
        return resourceReferenceType;
      }
    }

    return null;
  }

  public static async Task<IReadOnlyList<ResourceReferenceType>> PermittedAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService
  )
  {
    ArgumentNullException.ThrowIfNull(userClaimsPrincipal);
    ArgumentNullException.ThrowIfNull(authorizationService);
    if (userClaimsPrincipal.Identity?.IsAuthenticated != true)
    {
      return [];
    }

    List<ResourceReferenceType> permitted = [];
    foreach (ResourceReferenceType resourceReferenceType in All)
    {
      if (resourceReferenceType.Policy is null || (await authorizationService.AuthorizeAsync(userClaimsPrincipal, resourceReferenceType.Policy)).Succeeded)
      {
        permitted.Add(resourceReferenceType);
      }
    }

    return permitted;
  }
}
