#region Purpose
// Server-side handler for ListPrincipals: principal store + effective roles + gated profile fields.
#endregion

#region Design
// Lists all principals from IPrincipalStore (CreatedAt order from the port) and attaches
// effective RoleIds via IEffectiveRolesResolver so the SPA multi-select matches RequireRole.
// Task 328: the caller's admin.profiles.read is checked through CallerPermissionCheck, which
// evaluates a human session on its roles, an ordinary agent token on its scopes (never admin.*),
// and a linked agent acting for an administrator on that human's permissions ∩ its grant
// (task 409).
// Without the permission, DisplayName and Email stay null (no PII), and a Search or a sort by
// DisplayName/Email is 403 (PrincipalProblems.ProfileAccessRequired) instead of leaking through
// ordering. With it, profiles come from IProfileDirectory (platform port, TWA0009) in one batch;
// Search and sort use the same snapshot, including defaults for unopened and retired accounts.
// Sorting is in memory over the whole list (no paging yet): CreatedAt keeps store order
// (reversed when descending); DisplayName/Email compare OrdinalIgnoreCase with nulls last in
// both directions; Kind compares by enum name. Every sort breaks ties by store order.
// Sort: Stable ordering over the store order keeps ties deterministic.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Principals.Application;

using static TimeWarp.Architecture.Features.Admin.Principals.ListPrincipals;

public sealed partial class ListPrincipals
{
  public class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly IPrincipalStore PrincipalStore;
    private readonly IEffectiveRolesResolver EffectiveRolesResolver;
    private readonly CallerPermissionCheck CallerPermissionCheck;
    private readonly IProfileDirectory ProfileDirectory;

    public Handler(
      IPrincipalStore principalStore,
      IEffectiveRolesResolver effectiveRolesResolver,
      CallerPermissionCheck callerPermissionCheck,
      IProfileDirectory profileDirectory)
    {
      PrincipalStore = principalStore;
      EffectiveRolesResolver = effectiveRolesResolver;
      CallerPermissionCheck = callerPermissionCheck;
      ProfileDirectory = profileDirectory;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Query query,
      CancellationToken cancellationToken)
    {
      bool canReadProfiles = await CanReadProfilesAsync(cancellationToken).ConfigureAwait(false);
      string? search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();
      bool needsProfiles = search is not null
        || query.SortByPrincipalListSortColumn is PrincipalListSortColumn.DisplayName or PrincipalListSortColumn.Email;
      if (!canReadProfiles && needsProfiles)
      {
        return PrincipalProblems.ProfileAccessRequired();
      }

      IReadOnlyList<Principal> principals = await PrincipalStore
        .ListPrincipalsAsync(cancellationToken)
        .ConfigureAwait(false);

      AdminAccountLookup adminAccountLookup = await AdminAccountLookup.LoadAsync(
        PrincipalStore, ProfileDirectory, canReadProfiles,
        principals.Where(static principal => principal.MergedIntoPrincipalId is not null).Select(static principal => principal.Id),
        principals.Select(static principal => principal.Id), cancellationToken).ConfigureAwait(false);
      Dictionary<PrincipalId, ProfileDirectoryEntry> profiles = new(adminAccountLookup.Profiles);
      if (canReadProfiles)
      {
        foreach (Principal principal in principals)
        {
          if (!profiles.ContainsKey(principal.Id)) profiles.Add(principal.Id, ProfileDirectory.DefaultFor(principal));
        }

        if (search is not null)
        {
          principals = [.. principals.Where(principal =>
            profiles[principal.Id].DisplayName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
            profiles[principal.Id].Email?.Contains(search, StringComparison.OrdinalIgnoreCase) == true)];
        }
      }

      principals = Sort(principals, profiles, query.SortByPrincipalListSortColumn, query.SortDescending);

      var items = new PrincipalSummaryDto[principals.Count];
      for (int i = 0; i < principals.Count; i++)
      {
        Principal principal = principals[i];
        IReadOnlyList<RoleId> roles = await EffectiveRolesResolver
          .GetEffectiveRoleIdsAsync(principal.Id, cancellationToken)
          .ConfigureAwait(false);

        profiles.TryGetValue(principal.Id, out ProfileDirectoryEntry? profileDirectoryEntry);
        items[i] = new PrincipalSummaryDto(
          principal.Id,
          principal.PrincipalKind,
          principal.TrustTier,
          principal.IsActive,
          principal.IsQuarantined,
          [.. roles],
          profileDirectoryEntry?.DisplayName,
          profileDirectoryEntry?.Email,
          adminAccountLookup.FindSurvivor(principal.Id));
      }

      return new Response(items.Length, items);
    }

    private Task<bool> CanReadProfilesAsync(CancellationToken cancellationToken) =>
      CallerPermissionCheck.HasAsync(PermissionIds.AdminProfilesRead, cancellationToken);

    private static IReadOnlyList<Principal> Sort(
      IReadOnlyList<Principal> principals,
      Dictionary<PrincipalId, ProfileDirectoryEntry> profiles,
      PrincipalListSortColumn sortByPrincipalListSortColumn,
      bool descending)
    {
      if (sortByPrincipalListSortColumn == PrincipalListSortColumn.CreatedAt)
      {
        return descending ? [.. principals.Reverse()] : principals;
      }

      IEnumerable<Principal> ordered;
      if (sortByPrincipalListSortColumn == PrincipalListSortColumn.Kind)
      {
        ordered = descending
          ? principals.OrderByDescending(static principal => principal.PrincipalKind.ToString(), StringComparer.Ordinal)
          : principals.OrderBy(static principal => principal.PrincipalKind.ToString(), StringComparer.Ordinal);
        return [.. ordered];
      }

      string? Key(Principal principal)
      {
        if (!profiles.TryGetValue(principal.Id, out ProfileDirectoryEntry? profileDirectoryEntry))
        {
          return null;
        }

        return sortByPrincipalListSortColumn == PrincipalListSortColumn.DisplayName ? profileDirectoryEntry.DisplayName : profileDirectoryEntry.Email;
      }

      List<Principal> keyed = [.. principals.Where(principal => Key(principal) is not null)];
      List<Principal> missing = [.. principals.Where(principal => Key(principal) is null)];
      ordered = descending
        ? keyed.OrderByDescending(Key, StringComparer.OrdinalIgnoreCase)
        : keyed.OrderBy(Key, StringComparer.OrdinalIgnoreCase);
      return [.. ordered, .. missing];
    }
  }
}
