#region Purpose
// Domain aggregate for an identity subject: kind, trust progression, quarantine risk flag, optional display name.
#endregion

#region Design
// Hybrid model: PrincipalId is server-minted; credentials attach separately (1:N). Create(kind, id)
// accepts an id the SERVER pre-allocated earlier: passkey registration start keeps it
// with the challenge) — never a client-supplied value; empty ids are rejected like None kinds. Optional
// display name lives here; product progressive profile (email, prefs, update API) lives in
// template Features.Profiles — never a register/session/token gate. Agent principals need no
// linked human; optional Agent ↔ Human links live in template Features.AgentLinks.
//
// Trust (RFC D1 C refined):
// Progression is TrustTier (Provisional → Keyed → Funded → Established). Birth = Provisional, not Keyed.
// Risk is orthogonal IsQuarantined (not a tier). Free SetTrustTier removed.
// Promote(target) allows any strictly higher progression tier when not quarantined; rejects None/backward/same.
// RecordCredentialAttached: first credential always promotes Provisional → Keyed (even if quarantined);
//   risk is orthogonal — ops use IsActive / IsFundedAndActive. Store calls this on add.
// Named predicates (IsFundedAndActive, IsActive) so handlers never write tier >= Funded.
// MergeInto retires the source: MergedIntoPrincipalId is set, IsActive is false (orthogonal to
//   quarantine). Stores persist this via UpdatePrincipalAsync / MergePrincipalAsync. Un-merge is
//   out of scope.
// Rich PrincipalStatus taxonomy deferred while the write gates are unwritten.
//
// Clocks: Wave 1 ceremony-critical clocks (challenge/token stores) use optional
// TimeProvider; domain entity CreatedAt remains wall-clock DateTimeOffset.UtcNow with fuzzy tests.
// Full TimeProvider on domain entities is not required for the Wave 1 gate.
//
// Concurrency: Principal inherits Entity<PrincipalId>
// typed Id, identity-based (type+Id) equality, and the store-owned Version optimistic-concurrency
// token — instead of declaring its own Id property or hand-rolled equality. Version is NOT settable
// by domain code; Create always mints Version 0, and no method on this class bumps it. Stores
// rehydrate at a specific version via the internal Snapshot factory (construction-time only — see
// entity.cs's `Entity(TId, long)` ctor) and advance it by constructing a NEW instance with
// EntityVersion.Next(storedVersion); nothing here mutates Version in place. Full port conflict
// semantics live on IPrincipalStore's Design region.
//
// IAggregateRoot: deliberately NOT implemented. That marker opts a type into the nested-Invariants
// convention and the SaveChanges guard. AggregateDbContext would increment Version, and the store
// already advances it through EntityVersion.Next. The library cannot reference the web domain
// profile. Credential's copy-on-get byte arrays and SiteSettings' multi-valued attributes are not
// the generator's property shape, so Principal, Credential, and SiteSettings stay hand-written.
// Create, Promote, and RecordCredentialAttached stay the enforcement.
// IsFundedAndActive: True when funded-or-higher progression and not quarantined (never use ordinal
// tier comparisons).
// Snapshot: Store-only rehydration: copies already-valid state at a specific version — no id
// minting, no re-validation. Internal because it must only ever be called with state that already
// passed Create's guards (i.e. an existing Principal instance), never with caller-supplied raw
// fields.
#endregion

namespace TimeWarp.Identity;

public sealed class Principal : Entity<PrincipalId>
{
  private Principal(
    [TypeStemIdentifier("EF Core binds this constructor parameter to Entity<TId>.Id by name")] PrincipalId id,
    PrincipalKind principalKind,
    TrustTier trustTier,
    bool isQuarantined,
    DateTimeOffset createdAt,
    string? displayName,
    PrincipalId? mergedIntoPrincipalId,
    long version)
    : base(id, version)
  {
    PrincipalKind = principalKind;
    TrustTier = trustTier;
    IsQuarantined = isQuarantined;
    CreatedAt = createdAt;
    DisplayName = displayName;
    MergedIntoPrincipalId = mergedIntoPrincipalId;
  }

  public PrincipalKind PrincipalKind { get; }

  public TrustTier TrustTier { get; private set; }

  public bool IsQuarantined { get; private set; }

  public DateTimeOffset CreatedAt { get; }

  public string? DisplayName { get; private set; }

  public PrincipalId? MergedIntoPrincipalId { get; private set; }

  public bool IsActive => !IsQuarantined && MergedIntoPrincipalId is null;

  public bool IsFundedAndActive =>
    IsActive && TrustTier is TrustTier.Funded or TrustTier.Established;

  public static Principal Create(PrincipalKind principalKind) => Create(principalKind, PrincipalId.New());

  public static Principal Create(PrincipalKind principalKind, PrincipalId principalId)
  {
    if (!Enum.IsDefined(principalKind) || principalKind == PrincipalKind.None)
    {
      throw new ArgumentOutOfRangeException(nameof(principalKind), principalKind, "PrincipalKind must be a defined non-None value.");
    }

    if (principalId.IsEmpty)
    {
      throw new ArgumentException("PrincipalId cannot be empty.", nameof(principalId));
    }

    return new Principal(
      principalId,
      principalKind,
      TrustTier.Provisional,
      isQuarantined: false,
      DateTimeOffset.UtcNow,
      displayName: null,
      mergedIntoPrincipalId: null,
      version: 0);
  }

  internal Principal Snapshot(long version) =>
    new(Id, PrincipalKind, TrustTier, IsQuarantined, CreatedAt, DisplayName, MergedIntoPrincipalId, version);

  public void SetDisplayName(string? displayName)
  {
    if (displayName is null)
    {
      DisplayName = null;
      return;
    }

    string trimmed = displayName.Trim();
    DisplayName = trimmed.Length == 0 ? null : trimmed;
  }

  public void Promote(TrustTier targetTrustTier)
  {
    if (!Enum.IsDefined(targetTrustTier) || targetTrustTier == TrustTier.None)
    {
      throw new ArgumentOutOfRangeException(nameof(targetTrustTier), targetTrustTier, "TrustTier must be a defined non-None progression value.");
    }

    if (IsQuarantined)
    {
      throw new InvalidOperationException("Cannot promote a quarantined principal.");
    }

    if ((int)targetTrustTier <= (int)TrustTier)
    {
      throw new InvalidOperationException(
        $"Cannot promote from {TrustTier} to {targetTrustTier}; target must be a strictly higher progression tier.");
    }

    TrustTier = targetTrustTier;
  }

  public void RecordCredentialAttached()
  {
    if (TrustTier == TrustTier.Provisional)
    {
      TrustTier = TrustTier.Keyed;
    }
  }

  public void Quarantine()
  {
    IsQuarantined = true;
  }

  public void ClearQuarantine()
  {
    IsQuarantined = false;
  }

  public void MergeInto(PrincipalId targetPrincipalId)
  {
    if (targetPrincipalId.IsEmpty)
    {
      throw new ArgumentException("Target PrincipalId cannot be empty.", nameof(targetPrincipalId));
    }

    if (targetPrincipalId == Id)
    {
      throw new ArgumentException("A principal cannot merge into itself.", nameof(targetPrincipalId));
    }

    if (MergedIntoPrincipalId is not null)
    {
      throw new InvalidOperationException("Principal is already merged.");
    }

    MergedIntoPrincipalId = targetPrincipalId;
  }

  public void ApplyTrustAtLeast(TrustTier otherTrustTier)
  {
    if (!Enum.IsDefined(otherTrustTier) || otherTrustTier == TrustTier.None)
    {
      return;
    }

    if ((int)otherTrustTier > (int)TrustTier)
    {
      TrustTier = otherTrustTier;
    }
  }
}
