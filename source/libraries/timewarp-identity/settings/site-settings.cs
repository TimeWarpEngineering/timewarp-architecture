#region Purpose
// Singleton site-settings aggregate: runtime admin policy (Entra offered/bootstrap, tenant
// acceptance, passkey prompt) and the assistant's display name.
#endregion

#region Design
// configuration owns what is *wired* (client id, secret, authority tenant, PublicOrigin, scheme
// registration). This aggregate owns what is *allowed* at runtime and will accumulate
// (registration, agent keys, payment toggles, banners). Nothing is copied from configuration
// into this row: a missing row is created from Create's defaults, and from then on only the
// administrator's saves change it. One row, one concurrency token —
// copy IPrincipalStore, not IAggregateRoot/Profile: Version is store-CAS via Snapshot +
// EntityVersion.Next, not AggregateDbContext. SiteSettings therefore does not implement
// IAggregateRoot. It is not modelled yet. Task 638 aims to bring Ramani to this library.
// The generator currently refuses the multi-valued EntraAcceptedTenants and
// AuthenticationSetupIntendedItemIds attributes (TWE021).
// Entity<SiteSettingsId> with a well-known Singleton id rather than a
// dedicated singleton type so the store port stays Get/Add/Update like principals.
// Defaults: EntraSignInEnabled true (Microsoft 365 is offered whenever the host wires it, until an
// administrator switches it off), EntraAllowBootstrap false, PasskeyPromptMode Soft, AssistantName
// Akili, tenant acceptance Restricted with an empty list.
// AssistantName is stored trimmed; AssistantNameRules owns its rules so the contract validator
// agrees. RenameAssistant is separate from ReplacePolicy so an authentication save keeps the
// name, and the assistant page keeps the authentication policy.
// Entra tenant acceptance is this row (Restricted list or Any) plus the home tenant the caller
// passes to AcceptsEntraTenant. The home tenant is a GUID Authentication:Entra:TenantId, read from
// configuration on every check and never stored here, so the stored list holds only additional
// tenants. A stored list that also names the home tenant is left as it is.
// each accepted tenant is an id plus an optional domain. AcceptsEntraTenant matches the token tid
// only. EntraTenantAcceptanceInitialized is a stored column that no code reads; it is kept so no
// migration rewrites a stored row, and ReplaceEntraTenantAcceptance still sets it.
// AiByokMode is Allow unless an admin changes it.
// The zero value is Allow so a writer that omits the field does not turn personal keys off.
// PasskeyAudience defaults Anyone. The admin page is the only writer. Changing it needs a
// signed-in administrator, who already has an account. AdministratorsOnly would leave everyone
// else without a way in when Microsoft 365 is not offered; UpdateSiteSettings refuses that save,
// because only the web host knows whether Microsoft 365 is wired. PasskeyAudienceRules reads the
// value.
// AuthenticationSetupIntendedItemIds is the set of setup-checklist item ids an
// administrator has marked intended. The identity type stores the ids only. The settings
// feature decides which ids are in effect and drops an id whose condition is false, so a
// later return of that condition shows the item again.
// Do not fold PublicOrigin / client id / secret / authority tenant into this type.
// AssistantScopeMode and ScopeInstructions (task 620) keep Ask on the host or site key to this app.
// AssistantScopeMode's zero value is InstructionsOnly, so a migrated row stays scoped. ScopeInstructions
// is stored trimmed and empty means ScopeInstructionsRules.Default, so the default text can
// improve without rewriting rows. Nothing reseeds either one. Each has its own setter so the
// two AI page fields save separately.
// AssistantEnabled (task 635) is whether the in-app assistant (the Ask panel) is offered at all.
// It defaults true, so a migrated row keeps Ask. SetAssistantEnabled is its own setter, so the
// AI page and the Setup row's "This is intended" save it without touching any other field.
// SingletonId: Well-known singleton id for the one site-settings row. Never minted per environment.
// PasskeyAudience: Who may create an account with, add, or sign in with a passkey. Default Anyone.
// AcceptsEntraTenant: True when tenantId may sign in under the stored acceptance policy, or when
// it is the home tenant under Restricted. Guid.Empty is never accepted, and a null or empty home
// tenant adds nothing. The optional domain is not part of the match.
#endregion

namespace TimeWarp.Identity;

public sealed class SiteSettings : Entity<SiteSettingsId>
{
  public static SiteSettingsId SingletonSiteSettingsId { get; } =
    SiteSettingsId.From(Guid.Parse("6f1c2e90-2190-4006-8000-51ee77000001"));

  private SiteSettings(
    [TypeStemIdentifier("EF Core binds this constructor parameter to Entity<TId>.Id by name")] SiteSettingsId id,
    bool entraSignInEnabled,
    bool entraAllowBootstrap,
    PasskeyPromptMode passkeyPromptMode,
    string assistantName,
    EntraTenantAcceptanceMode entraTenantAcceptanceMode,
    IReadOnlyList<EntraAcceptedTenant> entraAcceptedTenants,
    bool entraTenantAcceptanceInitialized,
    AiByokMode aiByokMode,
    PasskeyAudience passkeyAudience,
    IReadOnlyList<string> authenticationSetupIntendedItemIds,
    AssistantScopeMode assistantScopeMode,
    string scopeInstructions,
    bool assistantEnabled,
    long version)
    : base(id, version)
  {
    EntraSignInEnabled = entraSignInEnabled;
    EntraAllowBootstrap = entraAllowBootstrap;
    PasskeyPromptMode = passkeyPromptMode;
    AssistantName = assistantName;
    EntraTenantAcceptanceMode = entraTenantAcceptanceMode;
    EntraAcceptedTenants = entraAcceptedTenants;
    EntraTenantAcceptanceInitialized = entraTenantAcceptanceInitialized;
    AiByokMode = aiByokMode;
    PasskeyAudience = passkeyAudience;
    AuthenticationSetupIntendedItemIds = authenticationSetupIntendedItemIds;
    AssistantScopeMode = assistantScopeMode;
    ScopeInstructions = scopeInstructions;
    AssistantEnabled = assistantEnabled;
  }

  public bool EntraSignInEnabled { get; private set; }

  public bool EntraAllowBootstrap { get; private set; }

  public PasskeyPromptMode PasskeyPromptMode { get; private set; }

  public string AssistantName { get; private set; }

  public EntraTenantAcceptanceMode EntraTenantAcceptanceMode { get; private set; }

  public IReadOnlyList<EntraAcceptedTenant> EntraAcceptedTenants { get; private set; }

  public bool EntraTenantAcceptanceInitialized { get; private set; }

  public AiByokMode AiByokMode { get; private set; }

  public PasskeyAudience PasskeyAudience { get; private set; }

  public IReadOnlyList<string> AuthenticationSetupIntendedItemIds { get; private set; }

  public AssistantScopeMode AssistantScopeMode { get; private set; }

  public string ScopeInstructions { get; private set; }

  public bool AssistantEnabled { get; private set; }

  public static SiteSettings Create(
    bool entraSignInEnabled = true,
    bool entraAllowBootstrap = false,
    PasskeyPromptMode passkeyPromptMode = PasskeyPromptMode.Soft,
    string assistantName = AssistantNameRules.Default,
    EntraTenantAcceptanceMode entraTenantAcceptanceMode = EntraTenantAcceptanceMode.Restricted,
    IEnumerable<EntraAcceptedTenant>? entraAcceptedTenants = null,
    bool entraTenantAcceptanceInitialized = true,
    AiByokMode aiByokMode = AiByokMode.Allow,
    PasskeyAudience passkeyAudience = PasskeyAudience.Anyone,
    IEnumerable<string>? authenticationSetupIntendedItemIds = null,
    AssistantScopeMode assistantScopeMode = AssistantScopeMode.InstructionsOnly,
    string scopeInstructions = "",
    bool assistantEnabled = true)
  {
    EnsurePasskeyPromptMode(passkeyPromptMode);
    EnsurePasskeyAudience(passkeyAudience);
    EnsureTenantAcceptanceMode(entraTenantAcceptanceMode);
    EnsureAiByokMode(aiByokMode);
    EnsureScopeMode(assistantScopeMode);
    return new SiteSettings(
      SingletonSiteSettingsId,
      entraSignInEnabled,
      entraAllowBootstrap,
      passkeyPromptMode,
      NormalizeAssistantName(assistantName),
      entraTenantAcceptanceMode,
      NormalizeAcceptedTenants(entraAcceptedTenants),
      entraTenantAcceptanceInitialized,
      aiByokMode,
      passkeyAudience,
      NormalizeIntendedItemIds(authenticationSetupIntendedItemIds),
      assistantScopeMode,
      NormalizeScopeInstructions(scopeInstructions),
      assistantEnabled,
      version: 0);
  }

  internal SiteSettings Snapshot(long version) =>
    new(
      Id,
      EntraSignInEnabled,
      EntraAllowBootstrap,
      PasskeyPromptMode,
      AssistantName,
      EntraTenantAcceptanceMode,
      EntraAcceptedTenants.ToArray(),
      EntraTenantAcceptanceInitialized,
      AiByokMode,
      PasskeyAudience,
      AuthenticationSetupIntendedItemIds.ToArray(),
      AssistantScopeMode,
      ScopeInstructions,
      AssistantEnabled,
      version);

  public void ReplacePolicy(
    bool entraSignInEnabled,
    bool entraAllowBootstrap,
    PasskeyPromptMode passkeyPromptMode)
  {
    EnsurePasskeyPromptMode(passkeyPromptMode);
    EntraSignInEnabled = entraSignInEnabled;
    EntraAllowBootstrap = entraAllowBootstrap;
    PasskeyPromptMode = passkeyPromptMode;
  }

  public void ReplaceEntraTenantAcceptance(
    EntraTenantAcceptanceMode entraTenantAcceptanceMode,
    IEnumerable<EntraAcceptedTenant>? acceptedTenants)
  {
    EnsureTenantAcceptanceMode(entraTenantAcceptanceMode);
    EntraTenantAcceptanceMode = entraTenantAcceptanceMode;
    EntraAcceptedTenants = NormalizeAcceptedTenants(acceptedTenants);
    EntraTenantAcceptanceInitialized = true;
  }

  public bool AcceptsEntraTenant([ExternalId("Microsoft Entra mints the tenant id.")] Guid tenantId, [ExternalId("Microsoft Entra mints the tenant id.")] Guid? homeTenantId)
  {
    if (tenantId == Guid.Empty)
    {
      return false;
    }

    if (EntraTenantAcceptanceMode == EntraTenantAcceptanceMode.Any)
    {
      return true;
    }

    if (EntraTenantAcceptanceMode != EntraTenantAcceptanceMode.Restricted)
    {
      return false;
    }

    if (homeTenantId == tenantId)
    {
      return true;
    }

    foreach (EntraAcceptedTenant entraAcceptedTenant in EntraAcceptedTenants)
    {
      if (entraAcceptedTenant.TenantId == tenantId)
      {
        return true;
      }
    }

    return false;
  }

  public void RenameAssistant(string assistantName) =>
    AssistantName = NormalizeAssistantName(assistantName);

  public void SetPasskeyAudience(PasskeyAudience passkeyAudience)
  {
    EnsurePasskeyAudience(passkeyAudience);
    PasskeyAudience = passkeyAudience;
  }

  public void ReplaceAuthenticationSetupIntended(IEnumerable<string>? itemIds) =>
    AuthenticationSetupIntendedItemIds = NormalizeIntendedItemIds(itemIds);

  public void SetAiByokMode(AiByokMode aiByokMode)
  {
    EnsureAiByokMode(aiByokMode);
    AiByokMode = aiByokMode;
  }

  public void SetScopeMode(AssistantScopeMode assistantScopeMode)
  {
    EnsureScopeMode(assistantScopeMode);
    AssistantScopeMode = assistantScopeMode;
  }

  public void SetAssistantEnabled(bool assistantEnabled) =>
    AssistantEnabled = assistantEnabled;

  public void SetScopeInstructions(string scopeInstructions) =>
    ScopeInstructions = NormalizeScopeInstructions(scopeInstructions);

  private static string NormalizeScopeInstructions(string scopeInstructions)
  {
    ArgumentNullException.ThrowIfNull(scopeInstructions);
    if (!ScopeInstructionsRules.IsValid(scopeInstructions))
    {
      throw new ArgumentException(
        $"ScopeInstructions must be at most {ScopeInstructionsRules.MaxLength} plain-text characters.",
        nameof(scopeInstructions));
    }

    return scopeInstructions.Trim();
  }

  private static void EnsureScopeMode(AssistantScopeMode assistantScopeMode)
  {
    if (!Enum.IsDefined(assistantScopeMode))
    {
      throw new ArgumentOutOfRangeException(
        nameof(assistantScopeMode),
        assistantScopeMode,
        "AssistantScopeMode must be InstructionsOnly or Off.");
    }
  }

  private static string NormalizeAssistantName(string assistantName)
  {
    ArgumentNullException.ThrowIfNull(assistantName);
    if (!AssistantNameRules.IsValid(assistantName))
    {
      throw new ArgumentException(
        $"AssistantName must be 1-{AssistantNameRules.MaxLength} plain-text characters.",
        nameof(assistantName));
    }

    return assistantName.Trim();
  }

  private static void EnsurePasskeyPromptMode(PasskeyPromptMode passkeyPromptMode)
  {
    if (!Enum.IsDefined(passkeyPromptMode))
    {
      throw new ArgumentOutOfRangeException(
        nameof(passkeyPromptMode),
        passkeyPromptMode,
        "PasskeyPromptMode must be Soft or Required.");
    }
  }

  private static void EnsurePasskeyAudience(PasskeyAudience passkeyAudience)
  {
    if (!Enum.IsDefined(passkeyAudience))
    {
      throw new ArgumentOutOfRangeException(
        nameof(passkeyAudience),
        passkeyAudience,
        "PasskeyAudience must be Anyone, ExistingAccounts, or AdministratorsOnly.");
    }
  }

  private static void EnsureAiByokMode(AiByokMode aiByokMode)
  {
    if (!Enum.IsDefined(aiByokMode))
    {
      throw new ArgumentOutOfRangeException(
        nameof(aiByokMode),
        aiByokMode,
        "AiByokMode must be Allow, Required, or Off.");
    }
  }

  private static void EnsureTenantAcceptanceMode(EntraTenantAcceptanceMode entraTenantAcceptanceMode)
  {
    if (!Enum.IsDefined(entraTenantAcceptanceMode))
    {
      throw new ArgumentOutOfRangeException(
        nameof(entraTenantAcceptanceMode),
        entraTenantAcceptanceMode,
        "EntraTenantAcceptanceMode must be Restricted or Any.");
    }
  }

  private static IReadOnlyList<EntraAcceptedTenant> NormalizeAcceptedTenants(
    IEnumerable<EntraAcceptedTenant>? tenants)
  {
    if (!EntraTenantIds.TryNormalize(tenants, out IReadOnlyList<EntraAcceptedTenant> normalized, out string? error))
    {
      throw new ArgumentException(error, nameof(tenants));
    }

    return normalized;
  }

  private static List<string> NormalizeIntendedItemIds(IEnumerable<string>? itemIds)
  {
    if (itemIds is null)
    {
      return [];
    }

    HashSet<string> seen = new(StringComparer.Ordinal);
    List<string> normalized = [];
    foreach (string itemId in itemIds)
    {
      if (string.IsNullOrWhiteSpace(itemId))
      {
        continue;
      }

      string trimmed = itemId.Trim();
      if (seen.Add(trimmed))
      {
        normalized.Add(trimmed);
      }
    }

    normalized.Sort(StringComparer.Ordinal);
    return normalized;
  }
}
