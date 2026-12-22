#region Purpose
// Connection-free coverage: Principal and Credential are on the PostgresDbContext model with
// schema identity, TypedId keys, Version concurrency tokens, bytea field access, and a unique
// (Type, Handle), and no Docker is required.
#endregion

namespace Identity_Model_Mapping_;

internal class Map
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Map>();

  public static async Task Principal_with_schema_typed_id_and_concurrency_token()
  {
    await using PostgresDbContext postgresDbContext = CreateModelOnlyContext();

    IEntityType entityType = postgresDbContext.Model.FindEntityType(typeof(Principal))
      .ShouldNotBeNull("Principal must be on the PostgresDbContext model");

    entityType.GetSchema().ShouldBe(PrincipalEntityTypeConfiguration.SchemaName);
    entityType.GetTableName().ShouldBe(PrincipalEntityTypeConfiguration.TableName);

    IProperty idProperty = entityType.FindProperty(nameof(Principal.Id)).ShouldNotBeNull();
    idProperty.ClrType.ShouldBe(typeof(PrincipalId));
    idProperty.GetValueConverter().ShouldNotBeNull("PrincipalId must convert to a store type (Guid)");

    IProperty versionProperty = entityType.FindProperty(nameof(Principal.Version)).ShouldNotBeNull();
    versionProperty.IsConcurrencyToken.ShouldBeTrue();
    versionProperty.GetPropertyAccessMode().ShouldBe(PropertyAccessMode.Property);
  }

  public static async Task Credential_with_bytea_field_access_unique_handle_and_concurrency_token()
  {
    await using PostgresDbContext postgresDbContext = CreateModelOnlyContext();

    IEntityType entityType = postgresDbContext.Model.FindEntityType(typeof(Credential))
      .ShouldNotBeNull("Credential must be on the PostgresDbContext model");

    entityType.GetSchema().ShouldBe(CredentialEntityTypeConfiguration.SchemaName);
    entityType.GetTableName().ShouldBe(CredentialEntityTypeConfiguration.TableName);

    IProperty idProperty = entityType.FindProperty(nameof(Credential.Id)).ShouldNotBeNull();
    idProperty.ClrType.ShouldBe(typeof(CredentialId));
    idProperty.GetValueConverter().ShouldNotBeNull();

    IProperty handleProperty = entityType.FindProperty(nameof(Credential.Handle)).ShouldNotBeNull();
    handleProperty.GetFieldName().ShouldBe("HandleField");
    handleProperty.GetPropertyAccessMode().ShouldBe(PropertyAccessMode.Field);

    IProperty materialProperty = entityType.FindProperty(nameof(Credential.PublicMaterial)).ShouldNotBeNull();
    materialProperty.GetFieldName().ShouldBe("PublicMaterialField");
    materialProperty.GetPropertyAccessMode().ShouldBe(PropertyAccessMode.Field);

    IProperty versionProperty = entityType.FindProperty(nameof(Credential.Version)).ShouldNotBeNull();
    versionProperty.IsConcurrencyToken.ShouldBeTrue();

    IIndex? uniqueHandleIndex = entityType.GetIndexes()
      .SingleOrDefault(index => index.IsUnique
        && index.Properties.Count == 2
        && index.Properties[0].Name == nameof(Credential.CredentialType)
        && index.Properties[1].Name == nameof(Credential.Handle));
    uniqueHandleIndex.ShouldNotBeNull("Unique index on (Type, Handle) is required for handle uniqueness");
  }

  public static async Task Credential_maps_nickname_and_registered_with_scalars_but_not_the_record_or_fingerprint()
  {
    await using PostgresDbContext postgresDbContext = CreateModelOnlyContext();

    IEntityType entityType = postgresDbContext.Model.FindEntityType(typeof(Credential)).ShouldNotBeNull();

    IProperty nicknameProperty = entityType.FindProperty(nameof(Credential.Nickname)).ShouldNotBeNull();
    nicknameProperty.IsNullable.ShouldBeTrue();
    nicknameProperty.GetMaxLength().ShouldBe(Credential.MaxNicknameLength);

    IProperty attachmentProperty = entityType.FindProperty("RegisteredAuthenticatorAttachment").ShouldNotBeNull();
    attachmentProperty.ClrType.ShouldBe(typeof(AuthenticatorAttachment));
    attachmentProperty.IsNullable.ShouldBeFalse();
    entityType.FindProperty("RegisteredBrowser").ShouldNotBeNull().GetMaxLength().ShouldBe(RegisteredWith.MaxFamilyLength);
    entityType.FindProperty("RegisteredOs").ShouldNotBeNull().GetMaxLength().ShouldBe(RegisteredWith.MaxFamilyLength);

    IProperty lastUsedAtProperty = entityType.FindProperty(nameof(Credential.LastUsedAt)).ShouldNotBeNull();
    lastUsedAtProperty.ClrType.ShouldBe(typeof(DateTimeOffset?));
    lastUsedAtProperty.IsNullable.ShouldBeTrue();

    entityType.FindProperty(nameof(Credential.RegisteredWith)).ShouldBeNull();
    entityType.FindProperty(nameof(Credential.Fingerprint)).ShouldBeNull();
    entityType.GetNavigations().ShouldNotContain(navigation => navigation.Name == nameof(Credential.RegisteredWith));
  }

  public static async Task PasskeyAudience_default_is_Anyone_and_old_flag_is_gone()
  {
    await using PostgresDbContext postgresDbContext = CreateModelOnlyContext();

    IEntityType entityType = postgresDbContext.Model.FindEntityType(typeof(SiteSettings)).ShouldNotBeNull();
    IProperty audienceProperty = entityType.FindProperty(nameof(SiteSettings.PasskeyAudience)).ShouldNotBeNull();
    audienceProperty.IsNullable.ShouldBeFalse();
    audienceProperty.GetDefaultValue().ShouldBe(PasskeyAudience.Anyone);
    entityType.FindProperty("AllowNewPasskeyAccounts").ShouldBeNull();
  }

  public static async Task AuthenticationSetupIntendedItemIds_is_required_jsonb()
  {
    await using PostgresDbContext postgresDbContext = CreateModelOnlyContext();

    IEntityType entityType = postgresDbContext.Model.FindEntityType(typeof(SiteSettings)).ShouldNotBeNull();
    IProperty marksProperty = entityType.FindProperty(nameof(SiteSettings.AuthenticationSetupIntendedItemIds)).ShouldNotBeNull();
    marksProperty.IsNullable.ShouldBeFalse();
    marksProperty.GetColumnType().ShouldBe("jsonb");
  }

  public static async Task Exposes_principals_and_credentials_dbsets()
  {
    await using PostgresDbContext postgresDbContext = CreateModelOnlyContext();
    postgresDbContext.PrincipalsDbSet.ShouldNotBeNull();
    postgresDbContext.CredentialsDbSet.ShouldNotBeNull();
  }

  private static PostgresDbContext CreateModelOnlyContext()
  {
    DbContextOptions<PostgresDbContext> dbContextOptions = new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql("Host=127.0.0.1;Database=model-only;Username=unused;Password=unused")
      .Options;
    return new PostgresDbContext(dbContextOptions);
  }
}
