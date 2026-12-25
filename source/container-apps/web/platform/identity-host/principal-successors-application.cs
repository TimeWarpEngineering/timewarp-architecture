#region Purpose
// Resolve a batch of historical account ids against a single snapshot of the account directory.
#endregion

#region Design
// Audit records always keep the account id at the time of the event. Resolve it for display
// or routing only. Preserve intermediate links so A to B to C never rewrites A's history.
#endregion

namespace TimeWarp.Architecture.Features;

public static class PrincipalSuccessors
{
  public static HashSet<PrincipalId> Resolve(IEnumerable<PrincipalId> ids, IReadOnlyList<Principal> principals)
  {
    ArgumentNullException.ThrowIfNull(ids);
    ArgumentNullException.ThrowIfNull(principals);
    var links = principals
      .Where(principal => principal.MergedIntoPrincipalId.HasValue)
      .ToDictionary(principal => principal.Id, principal => principal.MergedIntoPrincipalId!.Value);
    HashSet<PrincipalId> survivors = [];
    foreach (PrincipalId principalId in ids)
    {
      PrincipalId currentPrincipalId = principalId;
      int remaining = links.Count;
      while (links.TryGetValue(currentPrincipalId, out PrincipalId nextPrincipalId))
      {
        if (remaining-- == 0)
        {
          throw new InvalidOperationException("Account merge cycle detected.");
        }

        currentPrincipalId = nextPrincipalId;
      }

      survivors.Add(currentPrincipalId);
    }

    return survivors;
  }
}
