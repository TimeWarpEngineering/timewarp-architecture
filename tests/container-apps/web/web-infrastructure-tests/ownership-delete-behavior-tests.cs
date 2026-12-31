#region Purpose
// Compares Restrict, NoAction, ClientNoAction and ClientSetNull on PostgreSQL, including the owned
// collection cascade and the composition owner trigger the generator emits for a strict model.
#endregion

#region Design
// The teaching Tenant, Order, Customer and Line rows use the generated types and the generated
// configurations, so typed-id conversions and relationship cardinality cannot drift from the emitter.
// OrdersOwnershipGuards.Apply installs the BEFORE UPDATE trigger after EnsureCreated, because EF's
// create script does not emit triggers. A fresh context that loads only the principal, then Remove
// and SaveChanges, is the unloaded tracked delete. ExecuteDelete stays a separate case. Both must
// fail at the database and leave the principal, the dependent, the owned line and the foreign keys.
// Direct SQL that changes Line.OrderId to another existing order fails at the trigger, and the
// original row keeps its owner. A hand-written context remains for optional NoAction, ClientSetNull
// and ClientNoAction. The generator does not emit the first two. ClientNoAction text stays pinned
// by the generator test, and this context keeps that behavior beside the two excluded ones.
// The self-association context uses the generated one-to-one configuration. A second non-null
// reference to the same tenant is inserted with SQL, because tracking would move the existing
// reference instead of writing a duplicate. The unique index rejects it. Several null references
// are allowed.
// OrderLine also references Customer so that root resolution must follow the composition.
#endregion

namespace Ownership_Delete_Behavior_;

internal sealed class Restrict_And_NoAction
{
  private static readonly Lazy<Task<PostgresTestAvailability>> AvailabilityLazy =
    new(() => PostgresTestAvailability.ResolveAsync("timewarp_ownership_delete_tests"), LazyThreadSafetyMode.ExecutionAndPublication);

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Restrict_And_NoAction>();

  public static async Task Script_Should_EmitRestrictAndOmitNoAction()
  {
    string connectionString = await CreateDatabaseAsync();
    await using TeachingOrdersContext teachingOrdersContext = CreateTeaching(connectionString);
    await teachingOrdersContext.Database.EnsureCreatedAsync();
    string script = teachingOrdersContext.Database.GenerateCreateScript();
    script.ShouldContain("ON DELETE RESTRICT");
    script.ShouldContain("ON DELETE CASCADE");
    script.ShouldNotContain("ON DELETE NO ACTION");
    script.ShouldNotContain("ON DELETE SET NULL");
    script.ShouldNotContain("Line_owner_immutable");

    List<string> definitions = await ForeignKeysAsync(teachingOrdersContext);
    definitions.Count(definition => definition.Contains("ON DELETE RESTRICT", StringComparison.Ordinal)).ShouldBe(2);
    definitions.Count(definition => definition.Contains("ON DELETE CASCADE", StringComparison.Ordinal)).ShouldBe(2);
    definitions.Any(definition => definition.Contains("ON DELETE NO ACTION", StringComparison.Ordinal)).ShouldBeFalse();
    definitions.Any(definition => definition.Contains("ON DELETE SET NULL", StringComparison.Ordinal)).ShouldBeFalse();
    definitions.Any(definition => definition.Contains("REFERENCES \"Customer\"", StringComparison.Ordinal) && !definition.Contains("ON DELETE", StringComparison.Ordinal)).ShouldBeTrue();
    (await TriggerNamesAsync(teachingOrdersContext)).ShouldNotContain("Line_owner_immutable");
    (await TriggerNamesAsync(teachingOrdersContext)).ShouldNotContain("OrderLine_owner_immutable");

    TeachingInfrastructure.OrdersOwnershipGuards.Apply(teachingOrdersContext.Database);
    (await TriggerNamesAsync(teachingOrdersContext)).ShouldContain("Line_owner_immutable");
    (await TriggerNamesAsync(teachingOrdersContext)).ShouldContain("OrderLine_owner_immutable");
  }

  public static async Task LoadedRestrict_Should_ThrowAndKeepRows()
  {
    string connectionString = await CreateDatabaseAsync();
    TeachingIds.TenantId tenantId = TeachingIds.TenantId.New();
    TeachingIds.CustomerId customerId = TeachingIds.CustomerId.New();
    TeachingIds.OrderId orderId = TeachingIds.OrderId.New();
    await SeedAsync(connectionString, tenantId, customerId, orderId);

    await using (TeachingOrdersContext teachingOrdersContext = CreateTeaching(connectionString))
    {
      Teaching.Tenant tenant = await teachingOrdersContext.Set<Teaching.Tenant>().SingleAsync();
      _ = await teachingOrdersContext.Set<Teaching.Order>().ToListAsync();
      _ = await teachingOrdersContext.Set<Teaching.Customer>().ToListAsync();
      Should.Throw<InvalidOperationException>(() => teachingOrdersContext.Remove(tenant));
    }

    await AssertTeachingSurvivesAsync(connectionString, tenantId, customerId, orderId);
  }

  public static async Task UnloadedTrackedDelete_Should_RejectAndKeepTheOrder()
  {
    string connectionString = await CreateDatabaseAsync();
    TeachingIds.TenantId tenantId = TeachingIds.TenantId.New();
    TeachingIds.CustomerId customerId = TeachingIds.CustomerId.New();
    TeachingIds.OrderId orderId = TeachingIds.OrderId.New();
    await SeedAsync(connectionString, tenantId, customerId, orderId);

    await using (TeachingOrdersContext teachingOrdersContext = CreateTeaching(connectionString))
    {
      Teaching.Tenant tenant = await teachingOrdersContext.Set<Teaching.Tenant>().SingleAsync();
      teachingOrdersContext.Remove(tenant);
      Exception exception = await Should.ThrowAsync<Exception>(() => teachingOrdersContext.SaveChangesAsync());
      Postgres(exception).SqlState.ShouldBe(PostgresErrorCodes.ForeignKeyViolation);
    }

    await AssertTeachingSurvivesAsync(connectionString, tenantId, customerId, orderId);
  }

  public static async Task ExecuteDelete_Should_RejectAndKeepTheOrder()
  {
    string connectionString = await CreateDatabaseAsync();
    TeachingIds.TenantId tenantId = TeachingIds.TenantId.New();
    TeachingIds.CustomerId customerId = TeachingIds.CustomerId.New();
    TeachingIds.OrderId orderId = TeachingIds.OrderId.New();
    await SeedAsync(connectionString, tenantId, customerId, orderId);

    await using (TeachingOrdersContext teachingOrdersContext = CreateTeaching(connectionString))
    {
      PostgresException postgresException = await Should.ThrowAsync<PostgresException>(() =>
        teachingOrdersContext.Set<Teaching.Tenant>().ExecuteDeleteAsync());
      postgresException.SqlState.ShouldBe(PostgresErrorCodes.ForeignKeyViolation);
    }

    await AssertTeachingSurvivesAsync(connectionString, tenantId, customerId, orderId);
  }

  public static async Task ReverseDelete_Should_RejectForRequiredNoAction()
  {
    string connectionString = await CreateDatabaseAsync();
    TeachingIds.TenantId tenantId = TeachingIds.TenantId.New();
    TeachingIds.CustomerId customerId = TeachingIds.CustomerId.New();
    TeachingIds.OrderId orderId = TeachingIds.OrderId.New();
    await SeedAsync(connectionString, tenantId, customerId, orderId);

    await using (TeachingOrdersContext teachingOrdersContext = CreateTeaching(connectionString))
    {
      Teaching.Customer customer = await teachingOrdersContext.Set<Teaching.Customer>().SingleAsync();
      _ = await teachingOrdersContext.Set<Teaching.Order>().ToListAsync();
      Should.Throw<InvalidOperationException>(() => teachingOrdersContext.Remove(customer));
    }

    await using (TeachingOrdersContext teachingOrdersContext = CreateTeaching(connectionString))
    {
      PostgresException postgresException = await Should.ThrowAsync<PostgresException>(() =>
        teachingOrdersContext.Set<Teaching.Customer>().ExecuteDeleteAsync());
      postgresException.SqlState.ShouldBe(PostgresErrorCodes.ForeignKeyViolation);
    }

    await AssertTeachingSurvivesAsync(connectionString, tenantId, customerId, orderId);
  }

  public static async Task OptionalClientNoAction_Should_KeepTheForeignKey()
  {
    string connectionString = await CreateDatabaseAsync();
    Guid targetId = Guid.NewGuid();
    await using (OptionalDeleteContext optionalDeleteContext = CreateOptional(connectionString))
    {
      await optionalDeleteContext.Database.EnsureCreatedAsync();
      optionalDeleteContext.SampleTargetsDbSet.Add(new SampleTarget { Id = targetId });
      optionalDeleteContext.OptionalClientNoActionOrdersDbSet.Add(new OptionalClientNoActionOrder { Id = Guid.NewGuid(), TargetId = targetId });
      await optionalDeleteContext.SaveChangesAsync();
    }

    await using (OptionalDeleteContext optionalDeleteContext = CreateOptional(connectionString))
    {
      SampleTarget sampleTarget = await optionalDeleteContext.SampleTargetsDbSet.SingleAsync();
      _ = await optionalDeleteContext.OptionalClientNoActionOrdersDbSet.ToListAsync();
      optionalDeleteContext.Remove(sampleTarget);
      await Should.ThrowAsync<DbUpdateException>(() => optionalDeleteContext.SaveChangesAsync());
    }

    await using OptionalDeleteContext checkOptionalDeleteContext = CreateOptional(connectionString);
    (await checkOptionalDeleteContext.OptionalClientNoActionOrdersDbSet.SingleAsync()).TargetId.ShouldBe(targetId);
    (await checkOptionalDeleteContext.SampleTargetsDbSet.CountAsync()).ShouldBe(1);
  }

  public static async Task OptionalNoActionAndClientSetNull_Should_NullTheForeignKey()
  {
    string connectionString = await CreateDatabaseAsync();
    await using (OptionalDeleteContext optionalDeleteContext = CreateOptional(connectionString))
    {
      await optionalDeleteContext.Database.EnsureCreatedAsync();
      SampleTarget noActionSampleTarget = new() { Id = Guid.NewGuid() };
      SampleTarget setNullSampleTarget = new() { Id = Guid.NewGuid() };
      optionalDeleteContext.SampleTargetsDbSet.Add(noActionSampleTarget);
      optionalDeleteContext.SampleTargetsDbSet.Add(setNullSampleTarget);
      optionalDeleteContext.OptionalNoActionOrdersDbSet.Add(new OptionalNoActionOrder { Id = Guid.NewGuid(), TargetId = noActionSampleTarget.Id });
      optionalDeleteContext.OptionalClientSetNullOrdersDbSet.Add(new OptionalClientSetNullOrder { Id = Guid.NewGuid(), TargetId = setNullSampleTarget.Id });
      await optionalDeleteContext.SaveChangesAsync();
      optionalDeleteContext.ChangeTracker.Clear();
      SampleTarget trackedNoActionSampleTarget = await optionalDeleteContext.SampleTargetsDbSet.SingleAsync(sampleTarget => sampleTarget.Id == noActionSampleTarget.Id);
      _ = await optionalDeleteContext.OptionalNoActionOrdersDbSet.ToListAsync();
      optionalDeleteContext.Remove(trackedNoActionSampleTarget);
      await optionalDeleteContext.SaveChangesAsync();
      (await optionalDeleteContext.OptionalNoActionOrdersDbSet.SingleAsync()).TargetId.ShouldBeNull();
    }

    await using (OptionalDeleteContext optionalDeleteContext = CreateOptional(connectionString))
    {
      OptionalClientSetNullOrder optionalClientSetNullOrder = await optionalDeleteContext.OptionalClientSetNullOrdersDbSet.SingleAsync();
      SampleTarget sampleTarget = await optionalDeleteContext.SampleTargetsDbSet.SingleAsync(trackedSampleTarget => trackedSampleTarget.Id == optionalClientSetNullOrder.TargetId);
      optionalDeleteContext.Remove(sampleTarget);
      await optionalDeleteContext.SaveChangesAsync();
      (await optionalDeleteContext.OptionalClientSetNullOrdersDbSet.SingleAsync()).TargetId.ShouldBeNull();
    }
  }

  public static async Task OwnedLine_Should_DeleteOnRemoval_AndOwnerDeleteCascadesTheLine()
  {
    string connectionString = await CreateDatabaseAsync();
    TeachingIds.TenantId tenantId = TeachingIds.TenantId.New();
    TeachingIds.CustomerId customerId = TeachingIds.CustomerId.New();
    TeachingIds.OrderId orderId = TeachingIds.OrderId.New();
    await SeedAsync(connectionString, tenantId, customerId, orderId);

    await using (TeachingOrdersContext teachingOrdersContext = CreateTeaching(connectionString))
    {
      Teaching.Order order = await teachingOrdersContext.Set<Teaching.Order>().Include(trackedOrder => trackedOrder.Lines).SingleAsync();
      order.RemoveLine(order.Lines.Single());
      await teachingOrdersContext.SaveChangesAsync();
    }

    await using (TeachingOrdersContext teachingOrdersContext = CreateTeaching(connectionString))
    {
      Teaching.Order order = await teachingOrdersContext.Set<Teaching.Order>().Include(trackedOrder => trackedOrder.Lines).SingleAsync();
      order.Lines.ShouldBeEmpty();
      order.AddLine(new Teaching.Line("again"));
      await teachingOrdersContext.SaveChangesAsync();
      teachingOrdersContext.Remove(order);
      await teachingOrdersContext.SaveChangesAsync();
    }

    await using TeachingOrdersContext checkTeachingOrdersContext = CreateTeaching(connectionString);
    (await checkTeachingOrdersContext.Set<Teaching.Order>().CountAsync()).ShouldBe(0);
    (await checkTeachingOrdersContext.Set<Teaching.Tenant>().CountAsync()).ShouldBe(1);
    (await LineCountAsync(checkTeachingOrdersContext)).ShouldBe(0);
  }

  public static async Task Move_Should_ReassignOrRollBack()
  {
    string connectionString = await CreateDatabaseAsync();
    TeachingIds.TenantId tenantId = TeachingIds.TenantId.New();
    TeachingIds.TenantId otherTenantId = TeachingIds.TenantId.New();
    TeachingIds.CustomerId customerId = TeachingIds.CustomerId.New();
    TeachingIds.OrderId orderId = TeachingIds.OrderId.New();
    await SeedAsync(connectionString, tenantId, customerId, orderId);
    await using (TeachingOrdersContext teachingOrdersContext = CreateTeaching(connectionString))
    {
      teachingOrdersContext.Add(Teaching.Tenant.Create(otherTenantId, "other"));
      await teachingOrdersContext.SaveChangesAsync();
      await teachingOrdersContext.Database.ExecuteSqlAsync(
        $"UPDATE \"Order\" SET \"TenantId\" = {otherTenantId.Value} WHERE \"Id\" = {orderId.Value}");
    }

    await using (TeachingOrdersContext teachingOrdersContext = CreateTeaching(connectionString))
    {
      (await teachingOrdersContext.Set<Teaching.Order>().SingleAsync()).TenantId.ShouldBe(otherTenantId);
      await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction dbContextTransaction =
        await teachingOrdersContext.Database.BeginTransactionAsync();
      Guid missingTenantId = Guid.NewGuid();
      await Should.ThrowAsync<PostgresException>(() =>
        teachingOrdersContext.Database.ExecuteSqlAsync(
          $"UPDATE \"Order\" SET \"TenantId\" = {missingTenantId} WHERE \"Id\" = {orderId.Value}"));
      await dbContextTransaction.RollbackAsync();
    }

    await using TeachingOrdersContext checkTeachingOrdersContext = CreateTeaching(connectionString);
    (await checkTeachingOrdersContext.Set<Teaching.Order>().SingleAsync()).TenantId.ShouldBe(otherTenantId);
    (await LineOwnerAsync(checkTeachingOrdersContext, "sku")).ShouldBe(orderId.Value);
  }

  public static async Task DirectOwnerDelete_Should_LeaveTheOrder()
  {
    string connectionString = await CreateDatabaseAsync();
    TeachingIds.TenantId tenantId = TeachingIds.TenantId.New();
    TeachingIds.CustomerId customerId = TeachingIds.CustomerId.New();
    TeachingIds.OrderId orderId = TeachingIds.OrderId.New();
    await SeedAsync(connectionString, tenantId, customerId, orderId);
    await using TeachingOrdersContext teachingOrdersContext = CreateTeaching(connectionString);
    await Should.ThrowAsync<PostgresException>(() =>
      teachingOrdersContext.Database.ExecuteSqlAsync($"DELETE FROM \"Tenant\" WHERE \"Id\" = {tenantId.Value}"));
    await AssertTeachingSurvivesAsync(connectionString, tenantId, customerId, orderId);
  }

  public static async Task Status_Should_NotDelete()
  {
    string connectionString = await CreateDatabaseAsync();
    TeachingIds.TenantId tenantId = TeachingIds.TenantId.New();
    TeachingIds.CustomerId customerId = TeachingIds.CustomerId.New();
    TeachingIds.OrderId orderId = TeachingIds.OrderId.New();
    await SeedAsync(connectionString, tenantId, customerId, orderId);
    await using TeachingOrdersContext teachingOrdersContext = CreateTeaching(connectionString);
    Teaching.Order order = await teachingOrdersContext.Set<Teaching.Order>().SingleAsync();
    teachingOrdersContext.Entry(order).Property(trackedOrder => trackedOrder.Note).CurrentValue = "held";
    await teachingOrdersContext.SaveChangesAsync();
    (await teachingOrdersContext.Set<Teaching.Order>().CountAsync()).ShouldBe(1);
    (await teachingOrdersContext.Set<Teaching.Order>().SingleAsync()).Note.ShouldBe("held");
    (await LineOwnerAsync(teachingOrdersContext, "sku")).ShouldBe(orderId.Value);
  }

  public static async Task Reparent_Should_RejectAndKeepTheLine()
  {
    string connectionString = await CreateDatabaseAsync();
    TeachingIds.TenantId tenantId = TeachingIds.TenantId.New();
    TeachingIds.CustomerId customerId = TeachingIds.CustomerId.New();
    TeachingIds.OrderId orderId = TeachingIds.OrderId.New();
    TeachingIds.OrderId otherOrderId = TeachingIds.OrderId.New();
    await using (TeachingOrdersContext teachingOrdersContext = await OpenTeachingAsync(connectionString))
    {
      teachingOrdersContext.Add(Teaching.Tenant.Create(tenantId, "open"));
      teachingOrdersContext.Add(Teaching.Customer.Create(customerId, tenantId, "ada"));
      teachingOrdersContext.Add(Teaching.Order.Create(orderId, tenantId, customerId, "open", new Teaching.Line("sku")));
      teachingOrdersContext.Add(Teaching.Order.Create(otherOrderId, tenantId, customerId, "other", new Teaching.Line("other")));
      await teachingOrdersContext.SaveChangesAsync();
      await teachingOrdersContext.Database.ExecuteSqlAsync($"UPDATE \"Line\" SET \"Sku\" = {"next"} WHERE \"Sku\" = {"sku"}");
      (await LineOwnerAsync(teachingOrdersContext, "next")).ShouldBe(orderId.Value);
      PostgresException postgresException = await Should.ThrowAsync<PostgresException>(() =>
        teachingOrdersContext.Database.ExecuteSqlAsync(
          $"UPDATE \"Line\" SET \"OrderId\" = {otherOrderId.Value} WHERE \"Sku\" = {"next"}"));
      postgresException.SqlState.ShouldBe(PostgresErrorCodes.CheckViolation);
      postgresException.MessageText.ShouldContain("composition owner is immutable");
      (await LineOwnerAsync(teachingOrdersContext, "next")).ShouldBe(orderId.Value);
    }

    await using TeachingOrdersContext checkTeachingOrdersContext = CreateTeaching(connectionString);
    (await checkTeachingOrdersContext.Set<Teaching.Order>().CountAsync()).ShouldBe(2);
    (await LineOwnerAsync(checkTeachingOrdersContext, "next")).ShouldBe(orderId.Value);
    (await LineOwnerAsync(checkTeachingOrdersContext, "other")).ShouldBe(otherOrderId.Value);
  }

  public static async Task SelfAssociation_Should_RejectADuplicateReference()
  {
    string connectionString = await CreateDatabaseAsync();
    SelfIds.SelfTenantId principalSelfTenantId = SelfIds.SelfTenantId.New();
    SelfIds.SelfTenantId referencedSelfTenantId = SelfIds.SelfTenantId.New();
    SelfIds.SelfTenantId unreferencedSelfTenantId = SelfIds.SelfTenantId.New();
    SelfIds.SelfTenantId duplicateSelfTenantId = SelfIds.SelfTenantId.New();
    await using (SelfAssociationContext selfAssociationContext = await OpenSelfAsync(connectionString))
    {
      selfAssociationContext.Add(SelfTenants.Tenant.Create(principalSelfTenantId, "a", null));
      selfAssociationContext.Add(SelfTenants.Tenant.Create(referencedSelfTenantId, "b", principalSelfTenantId));
      selfAssociationContext.Add(SelfTenants.Tenant.Create(unreferencedSelfTenantId, "d", null));
      await selfAssociationContext.SaveChangesAsync();
      PostgresException postgresException = await Should.ThrowAsync<PostgresException>(() =>
        selfAssociationContext.Database.ExecuteSqlAsync(
          $"INSERT INTO \"Tenant\" (\"Id\", \"TenantId\", \"Name\", \"Version\") VALUES ({duplicateSelfTenantId.Value}, {principalSelfTenantId.Value}, {"c"}, {0})"));
      postgresException.SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
    }

    await using SelfAssociationContext checkSelfAssociationContext = CreateSelf(connectionString);
    (await checkSelfAssociationContext.Set<SelfTenants.Tenant>().CountAsync()).ShouldBe(3);
    SelfTenants.Tenant principalTenant = await checkSelfAssociationContext.Set<SelfTenants.Tenant>().SingleAsync(tenant => tenant.Id == principalSelfTenantId);
    principalTenant.TenantId.ShouldBeNull();
    SelfTenants.Tenant dependentTenant = await checkSelfAssociationContext.Set<SelfTenants.Tenant>().SingleAsync(tenant => tenant.Id == referencedSelfTenantId);
    dependentTenant.TenantId.ShouldBe(principalSelfTenantId);
    (await checkSelfAssociationContext.Set<SelfTenants.Tenant>().SingleAsync(tenant => tenant.Id == unreferencedSelfTenantId)).TenantId.ShouldBeNull();
    (await checkSelfAssociationContext.Set<SelfTenants.Tenant>().AnyAsync(tenant => tenant.Id == duplicateSelfTenantId)).ShouldBeFalse();
  }

  internal static async Task SeedAsync(
    string connectionString,
    TeachingIds.TenantId tenantId,
    TeachingIds.CustomerId customerId,
    TeachingIds.OrderId orderId)
  {
    await using TeachingOrdersContext teachingOrdersContext = await OpenTeachingAsync(connectionString);
    teachingOrdersContext.Add(Teaching.Tenant.Create(tenantId, "open"));
    teachingOrdersContext.Add(Teaching.Customer.Create(customerId, tenantId, "ada"));
    teachingOrdersContext.Add(Teaching.Order.Create(orderId, tenantId, customerId, "open", new Teaching.Line("sku")));
    await teachingOrdersContext.SaveChangesAsync();
  }

  private static async Task AssertTeachingSurvivesAsync(
    string connectionString,
    TeachingIds.TenantId tenantId,
    TeachingIds.CustomerId customerId,
    TeachingIds.OrderId orderId)
  {
    await using TeachingOrdersContext teachingOrdersContext = CreateTeaching(connectionString);
    (await teachingOrdersContext.Set<Teaching.Tenant>().CountAsync()).ShouldBe(1);
    (await teachingOrdersContext.Set<Teaching.Customer>().CountAsync()).ShouldBe(1);
    Teaching.Order order = await teachingOrdersContext.Set<Teaching.Order>().SingleAsync();
    order.Id.ShouldBe(orderId);
    order.TenantId.ShouldBe(tenantId);
    order.CustomerId.ShouldBe(customerId);
    (await teachingOrdersContext.Set<Teaching.Customer>().SingleAsync()).TenantId.ShouldBe(tenantId);
    (await LineOwnerAsync(teachingOrdersContext, "sku")).ShouldBe(orderId.Value);
  }

  private static async Task<Guid> LineOwnerAsync(TeachingOrdersContext teachingOrdersContext, string sku)
  {
    List<Guid> values = await teachingOrdersContext.Database
      .SqlQuery<Guid>($"SELECT \"OrderId\" AS \"Value\" FROM \"Line\" WHERE \"Sku\" = {sku}")
      .ToListAsync();
    values.Count.ShouldBe(1);
    return values[0];
  }

  private static async Task<int> LineCountAsync(TeachingOrdersContext teachingOrdersContext)
  {
    List<int> values = await teachingOrdersContext.Database
      .SqlQuery<int>($"SELECT COUNT(*)::int AS \"Value\" FROM \"Line\"")
      .ToListAsync();
    return values.Single();
  }

  private static async Task<List<string>> ForeignKeysAsync(TeachingOrdersContext teachingOrdersContext) =>
    await teachingOrdersContext.Database
      .SqlQuery<string>($"SELECT pg_get_constraintdef(oid) AS \"Value\" FROM pg_constraint WHERE contype = 'f'")
      .ToListAsync();

  private static async Task<List<string>> TriggerNamesAsync(TeachingOrdersContext teachingOrdersContext) =>
    await teachingOrdersContext.Database
      .SqlQuery<string>($"SELECT tgname::text AS \"Value\" FROM pg_trigger WHERE NOT tgisinternal")
      .ToListAsync();

  private static PostgresException Postgres(Exception exception)
  {
    for (Exception? currentException = exception; currentException is not null; currentException = currentException.InnerException)
    {
      if (currentException is PostgresException postgresException)
      {
        return postgresException;
      }
    }

    throw new InvalidOperationException("Expected a PostgresException.", exception);
  }

  internal static async Task<TeachingOrdersContext> OpenTeachingAsync(string connectionString)
  {
    TeachingOrdersContext teachingOrdersContext = CreateTeaching(connectionString);
    await teachingOrdersContext.Database.EnsureCreatedAsync();
    TeachingInfrastructure.OrdersOwnershipGuards.Apply(teachingOrdersContext.Database);
    return teachingOrdersContext;
  }

  private static async Task<SelfAssociationContext> OpenSelfAsync(string connectionString)
  {
    SelfAssociationContext selfAssociationContext = CreateSelf(connectionString);
    await selfAssociationContext.Database.EnsureCreatedAsync();
    return selfAssociationContext;
  }

  internal static async Task<string> CreateDatabaseAsync()
  {
    PostgresTestAvailability postgresTestAvailability = await AvailabilityLazy.Value;
    string databaseName = "own_" + Guid.NewGuid().ToString("N");
    string createDatabase = "CREATE DATABASE \"" + databaseName + "\"";
    await using (OwnershipAdminContext ownershipAdminContext = new(new DbContextOptionsBuilder<OwnershipAdminContext>().UseNpgsql(postgresTestAvailability.AdminConnectionString).Options))
    {
      await ownershipAdminContext.Database.ExecuteSqlRawAsync(createDatabase);
    }

    return new NpgsqlConnectionStringBuilder(postgresTestAvailability.AdminConnectionString)
    {
      Database = databaseName,
      Pooling = false,
    }.ConnectionString;
  }

  internal static TeachingOrdersContext CreateTeaching(string connectionString) =>
    new(new DbContextOptionsBuilder<TeachingOrdersContext>().UseNpgsql(connectionString).Options);

  private static SelfAssociationContext CreateSelf(string connectionString) =>
    new(new DbContextOptionsBuilder<SelfAssociationContext>().UseNpgsql(connectionString).Options);

  private static OptionalDeleteContext CreateOptional(string connectionString) =>
    new(new DbContextOptionsBuilder<OptionalDeleteContext>().UseNpgsql(connectionString).Options);
}

internal sealed class OwnershipAdminContext : DbContext
{
  public OwnershipAdminContext(DbContextOptions<OwnershipAdminContext> dbContextOptions) : base(dbContextOptions) { }
}

internal sealed class TeachingOrdersContext : TimeWarp.Foundation.Persistence.AggregateDbContext
{
  public TeachingOrdersContext(DbContextOptions<TeachingOrdersContext> dbContextOptions) : base(dbContextOptions) { }

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    ArgumentNullException.ThrowIfNull(modelBuilder);
    base.OnModelCreating(modelBuilder);
    modelBuilder.ApplyConfiguration(new TeachingInfrastructure.TenantEntityTypeConfiguration());
    modelBuilder.ApplyConfiguration(new TeachingInfrastructure.CustomerEntityTypeConfiguration());
    modelBuilder.ApplyConfiguration(new TeachingInfrastructure.OrderEntityTypeConfiguration());
    modelBuilder.ApplyConfiguration(new TeachingInfrastructure.OrderLineEntityTypeConfiguration());
  }
}

internal sealed class SelfAssociationContext : DbContext
{
  public SelfAssociationContext(DbContextOptions<SelfAssociationContext> dbContextOptions) : base(dbContextOptions) { }

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    ArgumentNullException.ThrowIfNull(modelBuilder);
    base.OnModelCreating(modelBuilder);
    modelBuilder.ApplyConfiguration(new SelfInfrastructure.TenantEntityTypeConfiguration());
  }
}

