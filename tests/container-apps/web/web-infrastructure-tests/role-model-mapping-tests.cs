#region Purpose
// Connection-free EF model coverage for the Role aggregate: identity.roles, the two owned
// collections on the pre-existing grant tables, and field access.
#endregion

namespace Role_Model_Mapping_;

internal class Map
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Map>();

  public static async Task Role_maps_to_identity_roles_with_typed_id_and_concurrency_token()
  {
    await using PostgresDbContext postgresDbContext = CreateModelOnlyContext();
    IEntityType roleEntityType = postgresDbContext.Model.FindEntityType(typeof(Role)).ShouldNotBeNull("Role must be on the PostgresDbContext model");

    roleEntityType.GetSchema().ShouldBe("identity");
    roleEntityType.GetTableName().ShouldBe("roles");
    IProperty idProperty = roleEntityType.FindProperty(nameof(Role.Id)).ShouldNotBeNull();
    idProperty.ClrType.ShouldBe(typeof(RoleId));
    idProperty.GetValueConverter().ShouldNotBeNull("RoleId must convert to a store type (RoleId)");
    roleEntityType.FindProperty(nameof(Role.Version)).ShouldNotBeNull().IsConcurrencyToken.ShouldBeTrue();
    roleEntityType.FindProperty(nameof(Role.IsProductRole)).ShouldBeNull("IsProductRole is derived, not stored");
  }

  public static async Task Permissions_own_identity_role_permissions_keyed_by_role_and_permission()
  {
    await using PostgresDbContext postgresDbContext = CreateModelOnlyContext();
    IEntityType ownedEntityType = OwnedType(postgresDbContext, nameof(Role.Permissions));

    ownedEntityType.GetSchema().ShouldBe("identity");
    ownedEntityType.GetTableName().ShouldBe(RoleEntityTypeConfiguration.PermissionsTableName);
    ownedEntityType.FindPrimaryKey().ShouldNotBeNull().Properties.Select(property => property.GetColumnName())
      .ShouldBe(["RoleId", "PermissionId"]);
    ownedEntityType.FindProperty(nameof(PermissionGrant.PermissionId)).ShouldNotBeNull().GetMaxLength().ShouldBe(128);
  }

  public static async Task Agent_scopes_own_identity_role_agent_scopes_keyed_by_role_and_scope()
  {
    await using PostgresDbContext postgresDbContext = CreateModelOnlyContext();
    IEntityType ownedEntityType = OwnedType(postgresDbContext, nameof(Role.AgentScopes));

    ownedEntityType.GetSchema().ShouldBe("identity");
    ownedEntityType.GetTableName().ShouldBe(RoleEntityTypeConfiguration.AgentScopesTableName);
    ownedEntityType.FindPrimaryKey().ShouldNotBeNull().Properties.Select(property => property.GetColumnName())
      .ShouldBe(["RoleId", "Scope"]);
    ownedEntityType.FindProperty(nameof(AgentScopeGrant.Scope)).ShouldNotBeNull().GetMaxLength().ShouldBe(64);
  }

  public static async Task Navigations_use_the_private_backing_lists()
  {
    await using PostgresDbContext postgresDbContext = CreateModelOnlyContext();
    IEntityType roleEntityType = postgresDbContext.Model.FindEntityType(typeof(Role)).ShouldNotBeNull();

    roleEntityType.FindNavigation(nameof(Role.Permissions)).ShouldNotBeNull().FieldInfo.ShouldNotBeNull().Name.ShouldBe("PermissionList");
    roleEntityType.FindNavigation(nameof(Role.AgentScopes)).ShouldNotBeNull().FieldInfo.ShouldNotBeNull().Name.ShouldBe("AgentScopeList");
  }

  private static IEntityType OwnedType(PostgresDbContext postgresDbContext, string navigation) =>
    postgresDbContext.Model.FindEntityType(typeof(Role)).ShouldNotBeNull()
      .FindNavigation(navigation).ShouldNotBeNull()
      .TargetEntityType;

  private static PostgresDbContext CreateModelOnlyContext()
  {
    DbContextOptions<PostgresDbContext> dbContextOptions = new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql("Host=127.0.0.1;Database=model-only;Username=unused;Password=unused")
      .Options;
    return new PostgresDbContext(dbContextOptions);
  }
}
