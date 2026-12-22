#region Purpose
// EF Core mapping for TimeWarp.Identity SiteSettings: schema identity, singleton row, store-CAS Version.
#endregion

#region Design
// Table identity.site_settings — alongside identity.principals, never inside principals.
// SiteSettings is port-backed (ISiteSettingsStore), not IAggregateRoot; Version is store-CAS plus
// .IsConcurrencyToken() like Principal. Task 306 stores tenant acceptance on the row:
// EntraTenantAcceptanceMode (int), EntraAcceptedTenants (jsonb entries via EntraTenantIds), and
// EntraTenantAcceptanceInitialized (a stored column no code reads; kept so no migration rewrites
// a stored row). Slice placement: mapping lives under features/settings/*-infrastructure.cs (settings
// product slice) even though the CLR type is TimeWarp.Identity — TWA0009 does not apply across
// assemblies. AssistantName (task 361) is a required varchar(AssistantNameRules.MaxLength); the
// AddSiteSettingsAssistantName migration fills existing rows with Akili, and new rows get it from
// SiteSettings.Create.
// PasskeyAudience (task 561) is a required int. It replaced task 553's AllowNewPasskeyAccounts
// bool; the migration maps true to Anyone and false to ExistingAccounts. The column default is
// Anyone, which is also the CLR zero value, so the default sentinel and an inserted Anyone agree.
// AuthenticationSetupIntendedItemIds (task 554) is a required jsonb string array. The column
// default is an empty array, so a row that already exists has no intended marks. The CLR
// unset value is null, and the property is never null, so an empty list is stored as empty.
// AssistantScopeMode (task 620) is a required int with default InstructionsOnly (0), so an existing row
// stays scoped. ScopeInstructions is a required varchar(ScopeInstructionsRules.MaxLength) with
// default '', which reads as ScopeInstructionsRules.Default. Both defaults equal the CLR zero
// or empty value, so the default sentinel and an inserted value agree.
// AssistantEnabled (task 635) is a required bool with default true, so an existing row keeps Ask.
// true is not the CLR zero value, so the sentinel is set to true: an inserted true takes the
// column default (the same value) and an inserted false is sent, not swapped for the default.
#endregion

namespace TimeWarp.Architecture.Features.Settings.Infrastructure;

public sealed class SiteSettingsEntityTypeConfiguration : IEntityTypeConfiguration<SiteSettings>
{
  public const string SchemaName = "identity";
  public const string TableName = "site_settings";

  public void Configure(EntityTypeBuilder<SiteSettings> builder)
  {
    builder.ToTable(TableName, SchemaName);

    builder.HasKey(siteSettings => siteSettings.Id);

    builder.Property(siteSettings => siteSettings.Id)
      .HasConversion
      (
        siteSettingsId => siteSettingsId.Value,
        value => SiteSettingsId.From(value)
      )
      .ValueGeneratedNever();

    builder.Property(siteSettings => siteSettings.EntraSignInEnabled).IsRequired();
    builder.Property(siteSettings => siteSettings.EntraAllowBootstrap).IsRequired();
    builder.Property(siteSettings => siteSettings.PasskeyPromptMode).IsRequired();
    builder.Property(siteSettings => siteSettings.EntraTenantAcceptanceMode)
      .IsRequired()
      .HasDefaultValue(EntraTenantAcceptanceMode.Restricted);
    builder.Property(siteSettings => siteSettings.EntraTenantAcceptanceInitialized)
      .IsRequired()
      .HasDefaultValue(false);
    builder.Property(siteSettings => siteSettings.EntraAcceptedTenants)
      .HasColumnType("jsonb")
      .IsRequired()
      .HasDefaultValueSql("'[]'::jsonb")
      .HasConversion(AcceptedTenantValueConverter, AcceptedTenantValueComparer);
    builder.Property(siteSettings => siteSettings.AssistantName)
      .IsRequired()
      .HasMaxLength(AssistantNameRules.MaxLength);
    builder.Property(siteSettings => siteSettings.AiByokMode)
      .IsRequired()
      .HasDefaultValue(AiByokMode.Allow);
    builder.Property(siteSettings => siteSettings.PasskeyAudience)
      .IsRequired()
      .HasDefaultValue(PasskeyAudience.Anyone);
    builder.Property(siteSettings => siteSettings.AssistantScopeMode)
      .IsRequired()
      .HasDefaultValue(AssistantScopeMode.InstructionsOnly);
    builder.Property(siteSettings => siteSettings.ScopeInstructions)
      .IsRequired()
      .HasMaxLength(ScopeInstructionsRules.MaxLength)
      .HasDefaultValue("");
    builder.Property(siteSettings => siteSettings.AssistantEnabled)
      .IsRequired()
      .HasDefaultValue(true)
      .HasSentinel(true);
    builder.Property(siteSettings => siteSettings.AuthenticationSetupIntendedItemIds)
      .HasColumnType("jsonb")
      .IsRequired()
      .HasDefaultValueSql("'[]'::jsonb")
      .HasConversion(IntendedItemIdValueConverter, IntendedItemIdValueComparer);

    builder.Property(siteSettings => siteSettings.Version)
      .IsConcurrencyToken()
      .UsePropertyAccessMode(PropertyAccessMode.Property);
  }

  private static readonly ValueConverter<IReadOnlyList<string>, string> IntendedItemIdValueConverter = new(
    ids => IntendedItemIdsToJson(ids),
    json => IntendedItemIdsFromJson(json));

  private static readonly ValueComparer<IReadOnlyList<string>> IntendedItemIdValueComparer = new(
    (left, right) => ItemIdsEqual(left, right),
    ids => ItemIdsHash(ids),
    ids => ids.ToArray());

  private static readonly ValueConverter<IReadOnlyList<EntraAcceptedTenant>, string> AcceptedTenantValueConverter = new(
    tenants => EntraTenantIds.ToJson(tenants),
    json => EntraTenantIds.FromJson(json));

  private static readonly ValueComparer<IReadOnlyList<EntraAcceptedTenant>> AcceptedTenantValueComparer = new(
    (left, right) => TenantsEqual(left, right),
    tenants => TenantsHash(tenants),
    tenants => tenants.ToArray());

  private static bool TenantsEqual(
    IReadOnlyList<EntraAcceptedTenant>? left,
    IReadOnlyList<EntraAcceptedTenant>? right)
  {
    if (ReferenceEquals(left, right))
    {
      return true;
    }

    if (left is null || right is null || left.Count != right.Count)
    {
      return false;
    }

    for (int index = 0; index < left.Count; index++)
    {
      if (left[index] != right[index])
      {
        return false;
      }
    }

    return true;
  }

  private static int TenantsHash(IReadOnlyList<EntraAcceptedTenant> tenants)
  {
    HashCode hashCode = new();
    foreach (EntraAcceptedTenant entraAcceptedTenant in tenants)
    {
      hashCode.Add(entraAcceptedTenant);
    }

    return hashCode.ToHashCode();
  }

  private static string IntendedItemIdsToJson(IReadOnlyList<string> ids) =>
    JsonSerializer.Serialize(ids);

  private static List<string> IntendedItemIdsFromJson(string json)
  {
    if (string.IsNullOrWhiteSpace(json))
    {
      return [];
    }

    return JsonSerializer.Deserialize<List<string>>(json) ?? [];
  }

  private static bool ItemIdsEqual(IReadOnlyList<string>? left, IReadOnlyList<string>? right)
  {
    if (ReferenceEquals(left, right))
    {
      return true;
    }

    if (left is null || right is null || left.Count != right.Count)
    {
      return false;
    }

    for (int index = 0; index < left.Count; index++)
    {
      if (!string.Equals(left[index], right[index], StringComparison.Ordinal))
      {
        return false;
      }
    }

    return true;
  }

  private static int ItemIdsHash(IReadOnlyList<string> ids)
  {
    HashCode hashCode = new();
    foreach (string id in ids)
    {
      hashCode.Add(id, StringComparer.Ordinal);
    }

    return hashCode.ToHashCode();
  }
}
