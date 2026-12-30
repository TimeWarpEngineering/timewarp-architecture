#region Purpose
// Endpoint-centric contract for listing the CALLER's own credentials (passkeys + agent keys) —
// task 104-005's read half of the credential-management surface.
#endregion

#region Design
// GET with no body: IncludeRevoked and Search travel on the query string. The request does not
// name its caller (task 458-008 removed the unread UserId); the handler resolves the caller via
// ICurrentPrincipalAccessor. Load-bearing IDOR rule (task 104-005): whose credentials this endpoint
// returns is decided ENTIRELY server-side — there is no "list someone else's credentials" shape to
// even request.
// CredentialSummary deliberately omits Handle and PublicMaterial (Credential's secret-ish binary
// material) — see Credential.cs's Design region for why those exist at all (lookup key / verification
// material); a list-your-own-credentials endpoint has no reason to ever put either on the wire, and
// doing so would hand a client a copy of authentication material it should never see even for its
// own credentials. Pinned by a json.ShouldNotContain assertion in the contract round-trip test, not
// just by this comment.
// IsActive is the wire-friendly derived flag (!IsRevoked) rather than re-deriving "active" from
// RevokedAt on the client — same "derive server-side, ship the answer" reasoning as other read
// contracts in this feature.
// Task 248-001 discriminators: Nickname (user-chosen, RenameCredential), Label (provider name —
// AAGUID map / Entra display — immutable), RegisteredWith (attachment + browser/OS FAMILY captured at
// registration; never a raw User-Agent), and Fingerprint — the last 8 hex of SHA-256(handle),
// computed server-side (CredentialFingerprint). Fingerprint is derived from the
// handle. It is one-way and 32 bits, so it discriminates rows without
// disclosing material. TenantLabel identifies the organization without the object id. The reflection + json.ShouldNotContain pins on Handle/PublicMaterial stay.
// Task 248-002: LastUsedAt (nullable; null = never used) is the server's stamp from
// Credential.LastUsedAt; the SPA renders it relative ("Last used 3 minutes ago" / "Never used") and
// restates it in the revoke confirmation. It is the last ctor parameter and defaults to null so the
// mock factory's second row is honest about a never-used passkey.
// Task 250: AccountHint (nullable) is Credential.AccountHint — display-only text naming the external
// account (Entra preferred_username, "steve@contoso.com"); the SPA renders it as the Entra row's
// title unless renamed, then in the context line. It is PII, which is acceptable here only because this endpoint returns the CALLER's
// own credentials (the IDOR rule above); it is never a key the client can send back. Last ctor
// parameter, default null, like LastUsedAt.
// [EndpointAuthorize] (task 182-006): PermissionIds.CredentialManageSelf via IPermissionEvaluator.
// Dual schemes (identity-session + agent-token): humans get the grant from SelfServicePermissions;
// agents need scope credential:manage → AgentScopePermissionSeed.
// Server-owned availability (task 282): the server decides which actions are valid now and ships
// the answer as typed flags — CredentialSummary.CanRevoke / CanRename per row and
// Response.CanLinkMicrosoft365 for the page — computed from CredentialRules and EntraSignInOffer. The SPA reads the flags to
// show or hide its buttons and keeps no copy of the rules; the endpoints still refuse a stale action
// and return 409. Typed flags, not an allowed-names list: the compiler checks every read, and there is no
// string vocabulary for the two sides to agree on. The flags ride on this read because Settings and
// Passkeys already load it, so the list and its availability always come from one snapshot. They
// are computed over the ACTIVE credentials whatever IncludeRevoked asks for (a revoked row is never
// revocable or renameable), and default to false so an old or partial payload shows no action.
// CanAddPasskey (task 561) is false only for a non-administrator under PasskeyAudience
// AdministratorsOnly, the same PasskeyAudiencePolicy the add-passkey endpoints enforce. Settings
// hides Create and Add existing from it, and the add-passkey prompt and Required gate apply only
// while it is true. Like the other flags it defaults to false; the mock factory sets it true.
// Task 345: Search narrows the list (CredentialSummary.Matches, case-insensitive over the display
// name, label, nickname, account hint, organization and fingerprint). DisplayName is the row's display text
// (nickname first, then Entra account hint or provider with fingerprint for Entra, provider or fingerprint for passkeys); it is derived, so it is not on
// the wire. [ReferenceableResource] makes this the "credential" @ type in Ask: only the caller's
// own credentials, as the IDOR rule above already guarantees.
// Clone: Immutable (get-only members), so a State clone can share the instance.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.CredentialManageSelf,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.AgentToken
)]
[ReferenceableResource
(
  "credential",
  "Credentials",
  ItemsProperty = nameof(GetCredentials.Response.Credentials),
  IdProperty = nameof(GetCredentials.CredentialSummary.CredentialId),
  LabelProperty = nameof(GetCredentials.CredentialSummary.DisplayName)
)]
public static partial class GetCredentials
{
  public const int MaxSearchLength = 200;

  [ApiRoute("api/identity/credentials", HttpVerb.Get)]
  [Operation("credentials.list", Description = "List the caller's passkeys and agent keys.", Group = "identity")]
  public sealed partial class Query : IAuthApiRequest, IQueryStringRouteProvider, IQuery<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Whether revoked credentials are included.")]
    public bool IncludeRevoked { get; set; }
    [Description("Optional text matched against display name, label, nickname, account hint, organization and fingerprint.")]
    public string? Search { get; set; }

    public string GetRouteWithQueryString()
    {
      var nameValueCollection = new NameValueCollection
      {
        { nameof(IncludeRevoked), IncludeRevoked.ToString() },
        { nameof(Search), string.IsNullOrWhiteSpace(Search) ? null : Search.Trim() },
      };
      return $"{GetRoute()}?{this.GetQueryString(nameValueCollection)}";
    }
  }

  public sealed class Validator : AbstractValidator<Query>
  {
    public Validator()
    {
      RuleFor(query => query.Search).MaximumLength(MaxSearchLength);
    }
  }

  public sealed class Response
  {
    [Description("The caller's credentials.")]
    public IReadOnlyList<CredentialSummary> Credentials { get; }
    [Description("True when Microsoft 365 sign-in is offered.")]
    public bool CanLinkMicrosoft365 { get; }
    [Description("True when the caller may add a passkey to this account under the site's passkey audience.")]
    public bool CanAddPasskey { get; }

    public Response(IReadOnlyList<CredentialSummary> credentials, bool canLinkMicrosoft365 = false, bool canAddPasskey = false)
    {
      Credentials = Guard.Against.Null(credentials);
      CanLinkMicrosoft365 = canLinkMicrosoft365;
      CanAddPasskey = canAddPasskey;
    }
  }

  public sealed class CredentialSummary : ICloneable
  {
    public object Clone() => this;

    [Description("The credential id.")]
    public CredentialId CredentialId { get; }
    [Description("The credential type.")]
    public CredentialType CredentialType { get; }
    [Description("Provider label (AAGUID / \"Microsoft 365\"); null when unknown.")]
    public string? Label { get; }
    [Description("User-chosen nickname; null until renamed.")]
    public string? Nickname { get; }
    [Description("The UTC instant the credential was registered.")]
    public DateTimeOffset CreatedAt { get; }
    [Description("The UTC instant the credential was revoked, or null when not revoked.")]
    public DateTimeOffset? RevokedAt { get; }
    [Description("True when the credential has not been revoked.")]
    public bool IsActive { get; }
    [Description("Registration context (attachment, browser family, OS family).")]
    public RegisteredWith RegisteredWith { get; }
    [Description("8 lowercase hex chars derived one-way from the handle; display-only.")]
    public string Fingerprint { get; }
    [Description("UTC instant of the most recent successful authentication; null when never used.")]
    public DateTimeOffset? LastUsedAt { get; }
    [Description("Display-only external account text (Entra preferred_username); null when not captured.")]
    public string? AccountHint { get; }
    [Description("Organization name or domain for a linked Microsoft 365 account. Falls back to Home organization or Domain unknown.")]
    public string? TenantLabel { get; }
    [Description("Linked Microsoft organization ID with optional display name and domain. Null for other credentials.")]
    public EntraAcceptedTenant? EntraAcceptedTenant { get; init; }
    [Description("True when the server would revoke this credential now (active, and not the last active one).")]
    public bool CanRevoke { get; }
    [Description("True when renaming this credential applies (active).")]
    public bool CanRename { get; }

    [Description("Nickname, else Microsoft account hint or fingerprint, else passkey provider or fingerprint.")]
    [System.Text.Json.Serialization.JsonIgnore]
    public string DisplayName =>
      !string.IsNullOrWhiteSpace(Nickname) ? Nickname
      : CredentialType == CredentialType.EntraAccount
        ? !string.IsNullOrWhiteSpace(AccountHint) ? AccountHint : $"{Label ?? "Microsoft 365"} {Fingerprint}"
      : !string.IsNullOrWhiteSpace(Label) ? Label
      : "Passkey " + Fingerprint;

    public static bool Matches(CredentialSummary credentialSummary, string? search)
    {
      ArgumentNullException.ThrowIfNull(credentialSummary);
      if (string.IsNullOrWhiteSpace(search))
      {
        return true;
      }

      string term = search.Trim();
      return Contains(credentialSummary.DisplayName, term)
        || Contains(credentialSummary.Label, term)
        || Contains(credentialSummary.Nickname, term)
        || Contains(credentialSummary.AccountHint, term)
        || Contains(credentialSummary.TenantLabel, term)
        || Contains(credentialSummary.EntraAcceptedTenant?.Domain, term)
        || Contains(credentialSummary.Fingerprint, term);
    }

    private static bool Contains(string? text, string term) =>
      text?.Contains(term, StringComparison.OrdinalIgnoreCase) == true;

    public CredentialSummary
    (
      CredentialId credentialId,
      CredentialType credentialType,
      string? label,
      string? nickname,
      DateTimeOffset createdAt,
      DateTimeOffset? revokedAt,
      bool isActive,
      RegisteredWith registeredWith,
      string fingerprint,
      DateTimeOffset? lastUsedAt = null,
      string? accountHint = null,
      bool canRevoke = false,
      bool canRename = false,
      string? tenantLabel = null
    )
    {
      if (credentialId.IsEmpty)
      {
        throw new ArgumentException("Id cannot be empty.", nameof(credentialId));
      }

      CredentialId = credentialId;
      CredentialType = credentialType;
      Label = label;
      Nickname = nickname;
      CreatedAt = createdAt;
      RevokedAt = revokedAt;
      IsActive = isActive;
      RegisteredWith = Guard.Against.Null(registeredWith);
      Fingerprint = Guard.Against.NullOrWhiteSpace(fingerprint);
      LastUsedAt = lastUsedAt;
      AccountHint = accountHint;
      TenantLabel = tenantLabel;
      CanRevoke = canRevoke;
      CanRename = canRename;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    return apiRequest =>
    {
      string? search = (apiRequest as Query)?.Search;
      CredentialSummary[] rows =
      [
        new CredentialSummary
        (
          CredentialId.New(),
          CredentialType.Passkey,
          "1Password",
          "Work laptop",
          DateTimeOffset.UtcNow.AddDays(-30),
          revokedAt: null,
          isActive: true,
          new RegisteredWith(AuthenticatorAttachment.Platform, "Chrome", "Windows"),
          "3f9a1c2e",
          lastUsedAt: DateTimeOffset.UtcNow.AddHours(-2),
          canRevoke: true,
          canRename: true
        ),
        new CredentialSummary
        (
          CredentialId.New(),
          CredentialType.Passkey,
          "1Password",
          nickname: null,
          DateTimeOffset.UtcNow.AddDays(-7),
          revokedAt: null,
          isActive: true,
          new RegisteredWith(AuthenticatorAttachment.CrossPlatform, "Safari", "iOS"),
          "b71e04dd",
          canRevoke: true,
          canRename: true
        )
      ];
      return new Response
      (
        [.. rows.Where(credentialSummary => CredentialSummary.Matches(credentialSummary, search))],
        canLinkMicrosoft365: false,
        canAddPasskey: true
      );
    };
  }
}
