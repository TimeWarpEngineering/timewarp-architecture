#region Purpose
// Match only tenant/object credentials, resolve merges and reconcile access through the lock guard.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal enum DirectoryChange { New, Changed, Lock, Unlock, Skipped }

internal sealed record DirectoryRow(DirectoryPerson DirectoryPerson, PrincipalId? OwnerPrincipalId,
  DirectoryChange DirectoryChange, string? Reason, DirectoryProfile? PreviousDirectoryProfile,
  string? LocalName, string? LocalEmail, bool Excluded, bool Selected)
{
  internal DirectoryProfile For(PrincipalId principalId) => new(principalId, DirectoryPerson.DisplayName?.Trim(),
    (DirectoryPerson.Mail ?? DirectoryPerson.UserPrincipalName)?.Trim(), DirectoryPerson.JobTitle,
    DirectoryPerson.Department, DirectoryPerson.OfficeLocation, true);
}

internal sealed class DirectoryAccounts(IPrincipalStore principalStore, IProfileStore profileStore,
  AccountLockService accountLockService, IAccountLockStore accountLockStore, IDirectoryInclusion directoryInclusion, IOptions<EntraAuthenticationOptions> options)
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

  internal async Task<List<DirectoryRow>> CompareAsync(DirectorySnapshot directorySnapshot,
    List<DirectoryPerson> people, CancellationToken cancellationToken)
  {
    var byId = people.ToDictionary(directoryPerson => directoryPerson.Id);
    List<DirectoryRow> rows = [];
    foreach (Guid key in byId.Keys.Union(directorySnapshot.Profiles.Keys))
    {
      directorySnapshot.Profiles.TryGetValue(key, out DirectoryProfile? previousDirectoryProfile);
      bool missing = !byId.TryGetValue(key, out DirectoryPerson? directoryPerson);
      directoryPerson ??= new(key, previousDirectoryProfile!.DisplayName, previousDirectoryProfile.Email,
        null, null, null, null, false, "", 0);
      Credential? credential = await principalStore.FindCredentialByHandleAsync(CredentialType.EntraAccount,
        EntraAccountHandle.Encode(Tenant, key), cancellationToken);
      string? reason = missing ? "Missing from directory" : directoryInclusion.SkipReason(directoryPerson);
      PrincipalId? ownerPrincipalId = credential?.PrincipalId ?? previousDirectoryProfile?.PrincipalId;
      Principal? principal = ownerPrincipalId is null ? null : await SurvivorAsync(ownerPrincipalId.Value, cancellationToken);
      Profile? profile = principal is null ? null : await profileStore.FindAsync(ProfileId.From(principal.Id.Value), cancellationToken);
      DirectoryRow directoryRow = new(directoryPerson, principal?.Id, DirectoryChange.Skipped, reason,
        previousDirectoryProfile, profile?.DisplayName, profile?.Email, reason is not null, false);
      if (reason is not null)
      {
        if (previousDirectoryProfile is not null && principal is { IsQuarantined: false })
          directoryRow = directoryRow with { DirectoryChange = DirectoryChange.Lock, Selected = !directorySnapshot.OmitLock.Contains(key) };
      }
      else if (credential?.IsRevoked == true || (credential is null && previousDirectoryProfile is not null))
      {
        directoryRow = directoryRow with { Reason = credential is null ? "Credential removed" : "Credential revoked" };
      }
      else if (principal is null)
      {
        directoryRow = directoryRow with { DirectoryChange = DirectoryChange.New, Selected = !directorySnapshot.OmitNew.Contains(key) };
      }
      else if (principal.IsQuarantined)
      {
        AccountLockEntry? latestAccountLockEntry = (await accountLockStore.HistoryAsync(principal.Id, cancellationToken)).FirstOrDefault();
        directoryRow = latestAccountLockEntry is { IsLocked: true } && latestAccountLockEntry.SyncName == Source
          ? directoryRow with { DirectoryChange = DirectoryChange.Unlock, Selected = true }
          : directoryRow with { Reason = "Locked by an administrator" };
      }
      else
      {
        directoryRow = directoryRow.For(principal.Id) == previousDirectoryProfile && profile is not null
          ? directoryRow with { Reason = "Up to date" }
          : directoryRow with { DirectoryChange = DirectoryChange.Changed, Selected = true };
      }

      rows.Add(directoryRow);
    }

    foreach (IGrouping<PrincipalId?, DirectoryRow> group in rows.Where(directoryRow => directoryRow.OwnerPrincipalId.HasValue)
      .GroupBy(directoryRow => directoryRow.OwnerPrincipalId).Where(group => group.Count() > 1).ToList())
    {
      DirectoryRow winnerDirectoryRow = group.OrderBy(directoryRow => directoryRow.Reason is null || directoryRow.Reason == "Up to date" ? 0 :
        directoryRow.DirectoryChange == DirectoryChange.Lock ? 1 : 2).ThenBy(directoryRow => directoryRow.DirectoryPerson.Id).First();
      foreach (DirectoryRow directoryRow in group.Where(directoryRow => directoryRow != winnerDirectoryRow))
        rows[rows.IndexOf(directoryRow)] = directoryRow with { DirectoryChange = DirectoryChange.Skipped, Selected = false, Reason = "Same surviving account" };
    }

    return rows;
  }

  internal async Task<DirectoryRun> ApplyAsync(DirectorySnapshot directorySnapshot, List<DirectoryRow> rows,
    DateTimeOffset now, PrincipalId actorPrincipalId, int skipped, CancellationToken cancellationToken)
  {
    List<PrincipalId> created = [], updated = [], locked = [], unlocked = [];
    int refused = 0;
    foreach (DirectoryRow directoryRow in rows)
    {
      DirectoryPerson directoryPerson = directoryRow.DirectoryPerson;
      PrincipalId principalId;
      if (directoryRow.OwnerPrincipalId is { } ownerPrincipalId)
      {
        principalId = ownerPrincipalId;
        if (directoryRow.DirectoryChange is DirectoryChange.Lock or DirectoryChange.Unlock)
        {
          bool locking = directoryRow.DirectoryChange == DirectoryChange.Lock;
          if (await accountLockService.SetFromSyncAsync(principalId, locking, Source, cancellationToken) is not null ||
            (await SurvivorAsync(principalId, cancellationToken)).IsQuarantined != locking)
          {
            refused++;
            continue;
          }

          if (locking)
          {
            locked.Add(principalId);
            continue;
          }

          unlocked.Add(principalId);
        }
        else
        {
          updated.Add(principalId);
        }
      }
      else
      {
        var principal = Principal.Create(PrincipalKind.Human);
        principal.SetDisplayName(directoryPerson.DisplayName);
        principalId = principal.Id;
        await principalStore.AddPrincipalAsync(principal, cancellationToken);
        await principalStore.AddCredentialAsync(Credential.Create(principalId, CredentialType.EntraAccount,
          EntraAccountHandle.Encode(Tenant, directoryPerson.Id), EntraIssuerMaterial.FromTenantId(Tenant),
          EntraIdTokenClaims.ProviderLabel, accountHint: directoryPerson.UserPrincipalName), cancellationToken);
        created.Add(principalId);
      }

      DirectoryProfile currentDirectoryProfile = directoryRow.For(principalId);
      await UpdateProfileAsync(currentDirectoryProfile, directoryRow.PreviousDirectoryProfile, cancellationToken);
      directorySnapshot.Profiles[directoryPerson.Id] = currentDirectoryProfile;
    }

    return new(now, actorPrincipalId, [.. created], [.. updated], [.. locked], [.. unlocked], skipped, refused);
  }

  internal static (string Name, string? Email) ProfileValues(string name, string? email,
    DirectoryProfile? previousDirectoryProfile, DirectoryProfile currentDirectoryProfile)
  {
    if ((name == ProfilePreferenceDefaults.DisplayName || name == previousDirectoryProfile?.DisplayName) &&
        currentDirectoryProfile.DisplayName is { Length: > 0 and <= Profile.DisplayNameMaxLength } displayName)
    {
      name = displayName;
    }

    if ((email is null || email == previousDirectoryProfile?.Email) && currentDirectoryProfile.Email is { Length: <= Profile.EmailMaxLength } address &&
        address.IndexOf('@', StringComparison.Ordinal) > 0 && !address.EndsWith('@', StringComparison.Ordinal))
    {
      email = address;
    }

    return (name, email);
  }

  private async Task UpdateProfileAsync(DirectoryProfile currentDirectoryProfile, DirectoryProfile? previousDirectoryProfile, CancellationToken cancellationToken)
  {
    var profileId = ProfileId.From(currentDirectoryProfile.PrincipalId.Value);
    Profile? storedProfile = await profileStore.FindAsync(profileId, cancellationToken);
    Profile profile = storedProfile ?? Profile.Create(profileId, ProfilePreferenceDefaults.DisplayName,
      ProfilePreferenceDefaults.Language, ProfilePreferenceDefaults.Region, ProfilePreferenceDefaults.Theme);
    string name = profile.DisplayName;
    string? email = profile.Email;
    (string nextName, string? nextEmail) = ProfileValues(name, email, previousDirectoryProfile, currentDirectoryProfile);
    if (nextName != name) profile.Rename(nextName);
    if (nextEmail != email) profile.SetEmail(nextEmail);

    if (storedProfile is null) await profileStore.AddAsync(profile, cancellationToken);
    else if (name != profile.DisplayName || email != profile.Email) await profileStore.UpdateAsync(profile, cancellationToken);
  }
}
