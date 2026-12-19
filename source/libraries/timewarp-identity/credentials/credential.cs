#region Purpose
// Authentication material bound to a principal: passkey, agent key, or Entra account, with type-dependent verification material and revoke/restore lifecycle.
#endregion

#region Design
// Multi-credential by model: many Credential rows per PrincipalId (list/revoke APIs come later). Handle is the lookup key
// (credential id / key id / Entra tid:oid). PublicMaterial is type-dependent verification material: COSE/SPKI public key
// for Passkey/AgentKey; UTF-8 issuer URI (EntraIssuerMaterial) for EntraAccount only. Hosts must never feed EntraAccount
// rows into WebAuthnAuthentication.Verify or AgentKeyProof.Verify — those APIs consume cryptographic public keys, not
// issuer URIs. Create copies inputs; getters return fresh copies so callers cannot mutate stored material
// (D8: keep byte[] copy-on-get for Wave 1).
// Empty PrincipalId rejected at Create. CredentialType.None rejected. Id is CredentialId (RFC D3), not raw Guid.
// Type and Handle are immutable after Create — store Update replaces by Id only (revoke / restore / label persistence); no handle migration.
// ReparentTo mutates in-memory PrincipalId for MergePrincipalAsync's own snapshot/replace path;
// UpdateCredentialAsync rejects PrincipalId changes (re-parent only via MergePrincipalAsync).
// Type/Handle stay put so the authenticator's credential id still looks up.
// Revoke is one-shot (throws if already revoked). Restore is the one-shot inverse (throws if not revoked) so Graph
// re-enable can reuse the same (Type, Handle) row; unique (Type, Handle) plus Find-returns-revoked makes re-insert of
// the same tid:oid impossible. Clocks: CreatedAt/RevokedAt remain wall-clock
// DateTimeOffset with fuzzy tests; ceremony challenge/token stores already take optional
// TimeProvider. Full TimeProvider on domain entities is not required for the Wave 1 gate.
//
// Concurrency: Credential inherits Entity<CredentialId>
// typed Id, identity-based (type+Id) equality, and the store-owned Version optimistic-concurrency
// token — instead of declaring its own Id property. Version is not settable by domain code; Create
// always mints Version 0. The private constructor is copy-free by design — HandleField/
// PublicMaterialField are stored as-is, not defensively copied — so every caller of the ctor (Create,
// Snapshot) is individually responsible for passing arrays it already owns; Create does this via
// `handle.ToArray`/`publicMaterial.ToArray` on the caller-supplied input, and Snapshot does the
// same on its OWN already-stored fields, so a store's rehydrated copy shares no array with the
// original instance it snapshotted (this is what keeps D8's "byte[] copy-on-get" guarantee intact
// across the concurrency-token seam — dropping either ToArray would let a caller mutate storage
// through a byte[] reference).
// Snapshot copies RevokedAt too — an incomplete snapshot (e.g. dropping RevokedAt) would silently
// let a revoked credential rehydrate as active, which is exactly the state-loss class this token
// exists to prevent.
//
// Add-time identity: Label is the PROVIDER name (AAGUID map — "Proton Pass";
// "Microsoft 365" for Entra — the account itself is AccountHint) and is immutable;
// Nickname is the USER's name for the row, optional, mutable via Rename (1..MaxNicknameLength chars after trim). The two were one field earlier (a
// caller-supplied label silently overwrote the provider name), which made same-provider rows
// indistinguishable once renamed. Rows created earlier: the postgres migration moves every
// agent-key Label into Nickname (agent keys have no provider, so that Label was always a user name);
// pre-existing passkey Labels cannot be told apart (AAGUID name vs user-typed) and stay as Label —
// such a row shows the old user name as its provider until renamed. In-memory stores start empty.
// RegisteredWith is captured once at Create (attachment + browser/OS
// family; see its Design region) and never changes. Fingerprint is computed from HandleField on demand
// (CredentialFingerprint) — display-safe, never the handle itself. Snapshot copies Nickname and
// RegisteredWith too — the same "incomplete snapshot silently loses state" reasoning as RevokedAt.
// RegisteredWith is mirrored into three PRIVATE scalar properties (Registered{Attachment,Browser,Os})
// that the EF mapping binds by name through the private constructor — chosen over an owned/complex
// type so the store's detach-and-attach replacement path (PersistReplacementAsync) stays a
// single-row operation. (EF rejects field-only properties whose name differs from the field, so
// these are properties, not fields.)
//
// Last-used: LastUsedAt is the UTC instant of the most recent successful
// authentication with this credential — null until the first one. It is set ONLY through MarkUsed
// (named mutation, no public setter) and is monotonic: MarkUsed ignores an instant at or before the
// current value, so a late-arriving stale write can never rewind the stamp. MarkUsed takes the
// instant from the caller (the write points own the clock — CredentialUsageRecorder) instead of
// reading UtcNow here, so coalescing and tests are deterministic; it is the one domain stamp that
// is NOT wall-clock-in-the-entity (CreatedAt/RevokedAt still are, D5). MarkUsed does not check
// IsRevoked: it is advisory display state, and every write point has already rejected a revoked
// credential before verifying — the guard belongs at the authentication ladder, not here.
// Persistence and the revoke race are the recorder's concern (see CredentialUsageRecorder's
// Design region: a last-used write that loses the Version CAS is DROPPED, never retried). Snapshot
// copies LastUsedAt — same "incomplete snapshot silently loses state" reasoning as RevokedAt.
//
// Account hint: AccountHint is DISPLAY-ONLY text naming the external account behind the
// credential — today the Entra ID token's preferred_username (UPN/email). It is never a lookup or join
// key (Entra joins on tid+oid in Handle, RFC 219 fork 1) and never a verification input. Unlike Label
// it is mutable, because the upstream value can change (UPN rename): SetAccountHint is the named
// mutation, and it returns whether the stored value changed so a sign-in refresh writes only on a
// real difference. Normalized like Label (trim, empty -> null) and capped at MaxAccountHintLength
// (truncated, not rejected — the value arrives from a token, and a hostile or odd claim must not fail
// a sign-in). PII: hosts expose it only on the caller's own credential list and never log it.
// Snapshot copies it — the same "incomplete snapshot silently loses state" reasoning as RevokedAt.
//
// Credential is not modelled yet. Task 638-012 ports it as a non-root «Entity» once the generator
// emits copy-on-get for Handle and PublicMaterial. Generated private-set byte arrays would expose
// the stored arrays. As for Principal, the store advances Version, so Credential does not
// implement IAggregateRoot. The host maps it today. Create, Revoke, and Restore enforce the rules.
// RegisteredAuthenticatorAttachment: Private scalar projections of RegisteredWith so the EF mapping (private
// properties mapped by name, see CredentialEntityTypeConfiguration) can persist three columns
// without an owned/complex type. Never read by domain code — RegisteredWith is the public surface.
// IDE0052 cannot see EF.
// Fingerprint: Display-safe 8-hex discriminator derived from the handle (never the handle itself).
// AccountHint: Display-only name of the external account behind the credential (Entra
// preferred_username); never a lookup key. Null when not captured.
// Snapshot: Store-only rehydration: copies already-valid state at a specific version — no id
// minting, no re-validation, and fresh byte[] copies (preserves D8) so the snapshot shares no
// storage with this instance. Internal because it must only ever be called on an existing
// Credential instance that already passed Create's guards.
// MarkUsed: Records a successful authentication at now. Monotonic: an instant at or before the current stamp
// is ignored (returns false) so a stale write never rewinds the stamp. Returns true when the stamp
// advanced.
#endregion

namespace TimeWarp.Identity;

public sealed class Credential : Entity<CredentialId>
{
  public const int MaxNicknameLength = 64;

  public const int MaxAccountHintLength = 256;

  private readonly byte[] HandleField;
  private readonly byte[] PublicMaterialField;

#pragma warning disable IDE0052
  private AuthenticatorAttachment RegisteredAuthenticatorAttachment { get; }
  private string? RegisteredBrowser { get; }
  private string? RegisteredOs { get; }
#pragma warning restore IDE0052

  private Credential(
    [TypeStemIdentifier("EF Core binds this constructor parameter to Entity<TId>.Id by name")] CredentialId id,
    PrincipalId principalId,
    CredentialType credentialType,
    byte[] handle,
    byte[] publicMaterial,
    DateTimeOffset createdAt,
    DateTimeOffset? revokedAt,
    string? label,
    string? nickname,
    AuthenticatorAttachment registeredAuthenticatorAttachment,
    string? registeredBrowser,
    string? registeredOs,
    DateTimeOffset? lastUsedAt,
    string? accountHint,
    long version)
    : base(id, version)
  {
    PrincipalId = principalId;
    CredentialType = credentialType;
    HandleField = handle;
    PublicMaterialField = publicMaterial;
    CreatedAt = createdAt;
    RevokedAt = revokedAt;
    Label = label;
    Nickname = nickname;
    RegisteredWith = new RegisteredWith(registeredAuthenticatorAttachment, registeredBrowser, registeredOs);
    RegisteredAuthenticatorAttachment = RegisteredWith.AuthenticatorAttachment;
    RegisteredBrowser = RegisteredWith.Browser;
    RegisteredOs = RegisteredWith.Os;
    LastUsedAt = lastUsedAt;
    AccountHint = accountHint;
  }

  public PrincipalId PrincipalId { get; private set; }

  public CredentialType CredentialType { get; }

#pragma warning disable CA1819 // Binary material is intentionally exposed as byte[] copies
  public byte[] Handle => HandleField.ToArray();

  public byte[] PublicMaterial => PublicMaterialField.ToArray();
#pragma warning restore CA1819

  public DateTimeOffset CreatedAt { get; }

  public DateTimeOffset? RevokedAt { get; private set; }

  public string? Label { get; }

  public string? Nickname { get; private set; }

  public RegisteredWith RegisteredWith { get; }

  public string Fingerprint => CredentialFingerprint.Compute(HandleField);

  public DateTimeOffset? LastUsedAt { get; private set; }

  public string? AccountHint { get; private set; }

  public bool IsRevoked => RevokedAt is not null;

  public static Credential Create(
    PrincipalId principalId,
    CredentialType credentialType,
    byte[] handle,
    byte[] publicMaterial,
    string? label = null,
    string? nickname = null,
    RegisteredWith? registeredWith = null,
    string? accountHint = null)
  {
    ArgumentNullException.ThrowIfNull(handle);
    ArgumentNullException.ThrowIfNull(publicMaterial);

    if (principalId.IsEmpty)
    {
      throw new ArgumentException("PrincipalId cannot be empty.", nameof(principalId));
    }

    if (!Enum.IsDefined(credentialType) || credentialType == CredentialType.None)
    {
      throw new ArgumentOutOfRangeException(nameof(credentialType), credentialType, "CredentialType must be a defined non-None value.");
    }

    if (handle.Length == 0)
    {
      throw new ArgumentException("Handle must be non-empty.", nameof(handle));
    }

    if (publicMaterial.Length == 0)
    {
      throw new ArgumentException("PublicMaterial must be non-empty.", nameof(publicMaterial));
    }

    string? normalizedLabel = NormalizeLabel(label);
    string? normalizedNickname = NormalizeNickname(nickname);
    RegisteredWith contextRegisteredWith = registeredWith ?? RegisteredWith.UnknownRegisteredWith;

    return new Credential(
      CredentialId.New(),
      principalId,
      credentialType,
      handle.ToArray(),
      publicMaterial.ToArray(),
      DateTimeOffset.UtcNow,
      revokedAt: null,
      normalizedLabel,
      normalizedNickname,
      contextRegisteredWith.AuthenticatorAttachment,
      contextRegisteredWith.Browser,
      contextRegisteredWith.Os,
      lastUsedAt: null,
      NormalizeAccountHint(accountHint),
      version: 0);
  }

  internal Credential Snapshot(long version) =>
    new(
      Id,
      PrincipalId,
      CredentialType,
      HandleField.ToArray(),
      PublicMaterialField.ToArray(),
      CreatedAt,
      RevokedAt,
      Label,
      Nickname,
      RegisteredWith.AuthenticatorAttachment,
      RegisteredWith.Browser,
      RegisteredWith.Os,
      LastUsedAt,
      AccountHint,
      version);

  public void Rename(string nickname)
  {
    ArgumentNullException.ThrowIfNull(nickname);

    string? normalized = NormalizeNickname(nickname);
    if (normalized is null)
    {
      throw new ArgumentException("Nickname must contain at least one non-whitespace character.", nameof(nickname));
    }

    Nickname = normalized;
  }

  public bool SetAccountHint(string? accountHint)
  {
    string? normalized = NormalizeAccountHint(accountHint);
    if (string.Equals(normalized, AccountHint, StringComparison.Ordinal))
    {
      return false;
    }

    AccountHint = normalized;
    return true;
  }

  public bool MarkUsed(DateTimeOffset now)
  {
    if (LastUsedAt is not null && now <= LastUsedAt.Value)
    {
      return false;
    }

    LastUsedAt = now;
    return true;
  }

  public void Revoke()
  {
    if (RevokedAt is not null)
    {
      throw new InvalidOperationException("Credential is already revoked.");
    }

    RevokedAt = DateTimeOffset.UtcNow;
  }

  public void Restore()
  {
    if (RevokedAt is null)
    {
      throw new InvalidOperationException("Credential is not revoked.");
    }

    RevokedAt = null;
  }

  public void ReparentTo(PrincipalId targetPrincipalId)
  {
    if (targetPrincipalId.IsEmpty)
    {
      throw new ArgumentException("Target PrincipalId cannot be empty.", nameof(targetPrincipalId));
    }

    if (targetPrincipalId == PrincipalId)
    {
      throw new InvalidOperationException("Credential is already on this principal.");
    }

    PrincipalId = targetPrincipalId;
  }

  private static string? NormalizeNickname(string? nickname)
  {
    if (nickname is null)
    {
      return null;
    }

    string trimmed = nickname.Trim();
    if (trimmed.Length == 0)
    {
      return null;
    }

    if (trimmed.Length > MaxNicknameLength)
    {
      throw new ArgumentException($"Nickname cannot exceed {MaxNicknameLength} characters after trimming.", nameof(nickname));
    }

    return trimmed;
  }

  private static string? NormalizeAccountHint(string? accountHint)
  {
    string? trimmed = NormalizeLabel(accountHint);
    return trimmed is { Length: > MaxAccountHintLength } ? trimmed[..MaxAccountHintLength] : trimmed;
  }

  private static string? NormalizeLabel(string? label)
  {
    if (label is null)
    {
      return null;
    }

    string trimmed = label.Trim();
    return trimmed.Length == 0 ? null : trimmed;
  }
}
