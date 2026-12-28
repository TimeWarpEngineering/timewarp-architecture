#region Purpose
// Match only tenant/object credentials, resolve merges and reconcile access through the lock guard.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal sealed record DirectoryRow(DirectoryPerson DirectoryPerson, PrincipalId? OwnerPrincipalId, string? Reason)
{
  internal string Decision => Reason ?? (OwnerPrincipalId is null ? "Create · new credential" : "Match · existing credential");
}

internal sealed class DirectoryAccounts(IPrincipalStore principalStore, IProfileStore profileStore,
  AccountLockService accountLockService, IDirectoryInclusion directoryInclusion, IOptions<EntraAuthenticationOptions> options)
{
  private readonly Guid Tenant = options.Value.HomeTenantId!.Value;
  private string Source => $"Microsoft 365/{Tenant:D}";

  private async Task<Principal> SurvivorAsync(PrincipalId principalId, CancellationToken cancellationToken)
  {
    HashSet<PrincipalId> seen = [];
    while (seen.Add(principalId))
    {
      Principal principal = await principalStore.GetPrincipalAsync(principalId, cancellationToken) ?? throw new InvalidOperationException();
      if (principal.MergedIntoPrincipalId is not { } survivorPrincipalId) return principal;
      principalId = survivorPrincipalId;
    }

    throw new InvalidOperationException();
  }

  internal async Task<List<DirectoryRow>> CompareAsync(List<DirectoryPerson> people, CancellationToken cancellationToken)
  {
    List<DirectoryRow> rows = [];
    foreach (DirectoryPerson directoryPerson in people.OrderBy(directoryPerson => directoryPerson.Id))
    {
      Credential? credential = await principalStore.FindCredentialByHandleAsync(CredentialType.EntraAccount,
        EntraAccountHandle.Encode(Tenant, directoryPerson.Id), cancellationToken);
      PrincipalId? ownerPrincipalId = credential is null ? null : (await SurvivorAsync(credential.PrincipalId, cancellationToken)).Id;
      rows.Add(new(directoryPerson, ownerPrincipalId, credential?.IsRevoked == true ? "Credential revoked" : directoryInclusion.SkipReason(directoryPerson)));
    }

    return rows;
  }

  internal async Task<DirectoryRun> ApplyAsync(DirectorySnapshot directorySnapshot, List<DirectoryRow> rows,
    DateTimeOffset now, bool approve, CancellationToken cancellationToken)
  {
    var included = rows.Where(directoryRow => directoryRow.Reason is null && !directorySnapshot.Excluded.Contains(directoryRow.DirectoryPerson.Id)).ToList();
    var active = included.Where(directoryRow => directoryRow.OwnerPrincipalId.HasValue).Select(directoryRow => directoryRow.OwnerPrincipalId!.Value).ToHashSet();
    Dictionary<PrincipalId, Principal> known = [];
    foreach ((Guid key, DirectoryProfile directoryProfile) in directorySnapshot.Profiles)
    {
      Principal principal = await SurvivorAsync(directoryProfile.PrincipalId, cancellationToken);
      known[principal.Id] = principal;
      directorySnapshot.Profiles[key] = directoryProfile with { PrincipalId = principal.Id, Included = false };
    }

    PrincipalId[] leaving = known.Values.Where(principal => !principal.IsQuarantined && !active.Contains(principal.Id))
      .Select(principal => principal.Id).OrderBy(principalId => principalId.Value).ToArray();
    bool brake = leaving.Length > 5 && leaving.Length * 10 > known.Count &&
      !(approve && directorySnapshot.Pending.SequenceEqual(leaving));
    directorySnapshot.Pending = brake ? leaving : [];
    int created = 0;
    int unlocked = 0;
    int refused = 0;
    foreach (DirectoryRow directoryRow in included)
    {
      DirectoryPerson directoryPerson = directoryRow.DirectoryPerson;
      Principal principal;
      if (directoryRow.OwnerPrincipalId is { } ownerPrincipalId)
      {
        principal = await SurvivorAsync(ownerPrincipalId, cancellationToken);
        if (principal.IsQuarantined)
        {
          await accountLockService.SetFromSyncAsync(principal.Id, false, Source, cancellationToken);
          if (!(await SurvivorAsync(principal.Id, cancellationToken)).IsQuarantined) unlocked++;
        }
      }
      else
      {
        principal = Principal.Create(PrincipalKind.Human);
        principal.SetDisplayName(directoryPerson.DisplayName);
        await principalStore.AddPrincipalAsync(principal, cancellationToken);
        await principalStore.AddCredentialAsync(Credential.Create(principal.Id, CredentialType.EntraAccount,
          EntraAccountHandle.Encode(Tenant, directoryPerson.Id), EntraIssuerMaterial.FromTenantId(Tenant),
          EntraIdTokenClaims.ProviderLabel, accountHint: directoryPerson.UserPrincipalName), cancellationToken);
        created++;
      }

      active.Add(principal.Id);
      directorySnapshot.Profiles.TryGetValue(directoryPerson.Id, out DirectoryProfile? previousDirectoryProfile);
      DirectoryProfile currentDirectoryProfile = new(principal.Id, directoryPerson.DisplayName?.Trim(), (directoryPerson.Mail ?? directoryPerson.UserPrincipalName)?.Trim(),
        directoryPerson.JobTitle, directoryPerson.Department, directoryPerson.OfficeLocation, true);
      await UpdateProfileAsync(currentDirectoryProfile, previousDirectoryProfile, cancellationToken);
      directorySnapshot.Profiles[directoryPerson.Id] = currentDirectoryProfile;
    }

    if (!brake)
    {
      foreach (PrincipalId principalId in leaving)
        if (await accountLockService.SetFromSyncAsync(principalId, true, Source, cancellationToken) is not null) refused++;
    }

    directorySnapshot.DirectoryPhase = brake ? DirectoryPhase.Brake : DirectoryPhase.On;
    directorySnapshot.Next = now.AddHours(1);
    return new(now, created, included.Count - created, rows.Count - included.Count, brake ? 0 : leaving.Length - refused,
      unlocked, refused, [.. active.Union(leaving)], brake ? "Locks paused" : "Completed");
  }

  private async Task UpdateProfileAsync(DirectoryProfile currentDirectoryProfile, DirectoryProfile? previousDirectoryProfile, CancellationToken cancellationToken)
  {
    var profileId = ProfileId.From(currentDirectoryProfile.PrincipalId.Value);
    Profile? storedProfile = await profileStore.FindAsync(profileId, cancellationToken);
    Profile profile = storedProfile ?? Profile.Create(profileId, ProfilePreferenceDefaults.DisplayName,
      ProfilePreferenceDefaults.Language, ProfilePreferenceDefaults.Region, ProfilePreferenceDefaults.Theme);
    string name = profile.DisplayName;
    string? email = profile.Email;
    if ((name == ProfilePreferenceDefaults.DisplayName || name == previousDirectoryProfile?.DisplayName) &&
        currentDirectoryProfile.DisplayName is { Length: > 0 and <= Profile.DisplayNameMaxLength } displayName)
    {
      profile.Rename(displayName);
    }

    if (email == previousDirectoryProfile?.Email && currentDirectoryProfile.Email is { Length: <= Profile.EmailMaxLength } address &&
        address.IndexOf('@', StringComparison.Ordinal) > 0 && !address.EndsWith('@', StringComparison.Ordinal))
    {
      profile.SetEmail(address);
    }

    if (storedProfile is null) await profileStore.AddAsync(profile, cancellationToken);
    else if (name != profile.DisplayName || email != profile.Email) await profileStore.UpdateAsync(profile, cancellationToken);
  }
}
