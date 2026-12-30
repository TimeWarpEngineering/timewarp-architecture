#region Purpose
// Resolve recorded principal ids for an admin page and load permitted profiles in one batch.
#endregion

#region Design
// The principal store owns chain traversal. Include only changed ids in the merge map,
// and combine their destinations with any profiles the page already needs.
#endregion

namespace TimeWarp.Architecture.Abstractions;

public sealed class AdminAccountLookup
{
  private readonly Dictionary<PrincipalId, PrincipalId> Successors;
  public IReadOnlyDictionary<PrincipalId, ProfileDirectoryEntry> Profiles { get; }

  private AdminAccountLookup(
    Dictionary<PrincipalId, PrincipalId> successors,
    IReadOnlyDictionary<PrincipalId, ProfileDirectoryEntry> profiles)
  {
    Successors = successors;
    Profiles = profiles;
  }

  public SurvivingAccount? FindSurvivor(PrincipalId principalId) =>
    Successors.TryGetValue(principalId, out PrincipalId survivorPrincipalId)
      ? new SurvivingAccount(survivorPrincipalId, Profiles.GetValueOrDefault(survivorPrincipalId)?.DisplayName)
      : null;

  public static async Task<AdminAccountLookup> LoadAsync(
    IPrincipalStore principalStore,
    IProfileDirectory profileDirectory,
    bool canReadProfiles,
    IEnumerable<PrincipalId> recordedPrincipalIds,
    IEnumerable<PrincipalId> profilePrincipalIds,
    CancellationToken cancellationToken,
    IReadOnlyDictionary<PrincipalId, Principal>? knownPrincipals = null)
  {
    PrincipalId[] recorded = [.. recordedPrincipalIds.Distinct()];
    Dictionary<PrincipalId, PrincipalId> successors = [];
    if (recorded.Length > 0)
    {
      IReadOnlyDictionary<PrincipalId, PrincipalId> resolved = await principalStore
        .ResolveSuccessorsAsync(recorded, cancellationToken).ConfigureAwait(false);
      foreach (KeyValuePair<PrincipalId, PrincipalId> keyValuePair in resolved)
      {
        if (keyValuePair.Key != keyValuePair.Value) successors.Add(keyValuePair.Key, keyValuePair.Value);
      }
    }

    PrincipalId[] requested = canReadProfiles ? [.. profilePrincipalIds.Union(successors.Values)] : [];
    if (requested.Length == 0) return new AdminAccountLookup(successors, new Dictionary<PrincipalId, ProfileDirectoryEntry>());

    Dictionary<PrincipalId, ProfileDirectoryEntry> profiles = new(
      await profileDirectory.FindManyAsync(requested, cancellationToken).ConfigureAwait(false));
    foreach (PrincipalId principalId in requested)
    {
      if (profiles.ContainsKey(principalId)) continue;
      Principal? principal = knownPrincipals?.GetValueOrDefault(principalId)
        ?? await principalStore.GetPrincipalAsync(principalId, cancellationToken).ConfigureAwait(false);
      if (principal is not null) profiles.Add(principalId, profileDirectory.DefaultFor(principal));
    }

    return new AdminAccountLookup(successors, profiles);
  }
}
