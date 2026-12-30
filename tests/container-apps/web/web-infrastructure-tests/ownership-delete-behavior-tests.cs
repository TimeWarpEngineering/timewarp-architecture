#region Purpose
// Compares Restrict, NoAction, ClientNoAction and ClientSetNull on one PostgreSQL database, including
// the owned-collection cascade the generator leaves to EF's convention.
#endregion

#region Design
// Task 724. These types mirror the generated mapping. They are not product aggregates. Restrict emits
// ON DELETE RESTRICT. NoAction, ClientNoAction and ClientSetNull omit the clause and store PostgreSQL's
// default, confdeltype a. A required tracked delete throws InvalidOperationException inside Remove
// when the dependent is loaded, before SaveChanges. ExecuteDelete and direct SQL throw
// PostgresException with SqlState 23503; Npgsql does not wrap that failure in DbUpdateException.
// An optional ClientNoAction delete throws DbUpdateException and leaves the foreign key. Optional
// NoAction and ClientSetNull null the tracked foreign key and the save succeeds, which is why the
// generator does not emit them for an association. Direct SQL that points an aggregation foreign key
// at a missing owner rolls back. A status write does not delete a row. Entity-composition reparent
// is not asserted here: that shape is TWE022 until a trigger rejects the update.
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
    await using OwnershipDeleteContext ownershipDeleteContext = Create(connectionString);
    await ownershipDeleteContext.Database.EnsureCreatedAsync();
    string script = ownershipDeleteContext.Database.GenerateCreateScript();
    script.ShouldContain("ON DELETE RESTRICT");
    script.ShouldContain("ON DELETE CASCADE");
    script.ShouldNotContain("ON DELETE NO ACTION");
    script.ShouldNotContain("ON DELETE SET NULL");

    List<string> definitions = await ForeignKeysAsync(ownershipDeleteContext);
    definitions.Count(definition => definition.Contains("ON DELETE RESTRICT", StringComparison.Ordinal)).ShouldBe(1);
    definitions.Count(definition => definition.Contains("ON DELETE CASCADE", StringComparison.Ordinal)).ShouldBe(1);
    definitions.Any(definition => definition.Contains("ON DELETE NO ACTION", StringComparison.Ordinal)).ShouldBeFalse();
    definitions.Any(definition => definition.Contains("ON DELETE SET NULL", StringComparison.Ordinal)).ShouldBeFalse();
    definitions.Count(definition => definition.Contains("REFERENCES targets", StringComparison.Ordinal) && !definition.Contains("ON DELETE", StringComparison.Ordinal)).ShouldBeGreaterThan(0);
  }

  public static async Task LoadedRestrict_Should_ThrowAndKeepRows()
  {
    string connectionString = await CreateDatabaseAsync();
    Guid ownerId = Guid.NewGuid();
    Guid targetId = Guid.NewGuid();
    Guid orderId = Guid.NewGuid();
    await SeedAsync(connectionString, ownerId, targetId, orderId);

    await using (OwnershipDeleteContext ownershipDeleteContext = Create(connectionString))
    {
      SampleOwner sampleOwner = await ownershipDeleteContext.SampleOwnersDbSet.SingleAsync();
      _ = await ownershipDeleteContext.SampleOrdersDbSet.ToListAsync();
      Should.Throw<InvalidOperationException>(() => ownershipDeleteContext.Remove(sampleOwner));
    }

    await using OwnershipDeleteContext checkOwnershipDeleteContext = Create(connectionString);
    (await checkOwnershipDeleteContext.SampleOwnersDbSet.CountAsync()).ShouldBe(1);
    (await checkOwnershipDeleteContext.SampleOrdersDbSet.CountAsync()).ShouldBe(1);
    (await checkOwnershipDeleteContext.SampleOrdersDbSet.SingleAsync()).OwnerId.ShouldBe(ownerId);
  }

  public static async Task UnloadedDelete_Should_RejectAndKeepTheOrder()
  {
    string connectionString = await CreateDatabaseAsync();
    Guid ownerId = Guid.NewGuid();
    await SeedAsync(connectionString, ownerId, Guid.NewGuid(), Guid.NewGuid());
    await using (OwnershipDeleteContext ownershipDeleteContext = Create(connectionString))
    {
      PostgresException postgresException = await Should.ThrowAsync<PostgresException>(() =>
        ownershipDeleteContext.SampleOwnersDbSet.ExecuteDeleteAsync());
      postgresException.SqlState.ShouldBe(PostgresErrorCodes.ForeignKeyViolation);
    }

    await using OwnershipDeleteContext checkOwnershipDeleteContext = Create(connectionString);
    (await checkOwnershipDeleteContext.SampleOrdersDbSet.CountAsync()).ShouldBe(1);
    (await checkOwnershipDeleteContext.SampleOrdersDbSet.SingleAsync()).OwnerId.ShouldBe(ownerId);
  }

  public static async Task ReverseDelete_Should_RejectForRequiredNoAction()
  {
    string connectionString = await CreateDatabaseAsync();
    Guid targetId = Guid.NewGuid();
    await SeedAsync(connectionString, Guid.NewGuid(), targetId, Guid.NewGuid());

    await using (OwnershipDeleteContext ownershipDeleteContext = Create(connectionString))
    {
      SampleTarget sampleTarget = await ownershipDeleteContext.SampleTargetsDbSet.SingleAsync();
      _ = await ownershipDeleteContext.SampleOrdersDbSet.ToListAsync();
      Should.Throw<InvalidOperationException>(() => ownershipDeleteContext.Remove(sampleTarget));
    }

    await using (OwnershipDeleteContext ownershipDeleteContext = Create(connectionString))
    {
      PostgresException postgresException = await Should.ThrowAsync<PostgresException>(() =>
        ownershipDeleteContext.SampleTargetsDbSet.ExecuteDeleteAsync());
      postgresException.SqlState.ShouldBe(PostgresErrorCodes.ForeignKeyViolation);
    }

    await using OwnershipDeleteContext checkOwnershipDeleteContext = Create(connectionString);
    (await checkOwnershipDeleteContext.SampleTargetsDbSet.CountAsync()).ShouldBe(1);
    (await checkOwnershipDeleteContext.SampleOrdersDbSet.SingleAsync()).TargetId.ShouldBe(targetId);
  }

  public static async Task OptionalClientNoAction_Should_KeepTheForeignKey()
  {
    string connectionString = await CreateDatabaseAsync();
    Guid targetId = Guid.NewGuid();
    await using (OwnershipDeleteContext ownershipDeleteContext = Create(connectionString))
    {
      await ownershipDeleteContext.Database.EnsureCreatedAsync();
      ownershipDeleteContext.SampleTargetsDbSet.Add(new SampleTarget { Id = targetId });
      ownershipDeleteContext.OptionalClientNoActionOrdersDbSet.Add(new OptionalClientNoActionOrder { Id = Guid.NewGuid(), TargetId = targetId });
      await ownershipDeleteContext.SaveChangesAsync();
    }

    await using (OwnershipDeleteContext ownershipDeleteContext = Create(connectionString))
    {
      SampleTarget sampleTarget = await ownershipDeleteContext.SampleTargetsDbSet.SingleAsync();
      _ = await ownershipDeleteContext.OptionalClientNoActionOrdersDbSet.ToListAsync();
      ownershipDeleteContext.Remove(sampleTarget);
      await Should.ThrowAsync<DbUpdateException>(() => ownershipDeleteContext.SaveChangesAsync());
    }

    await using OwnershipDeleteContext checkOwnershipDeleteContext = Create(connectionString);
    (await checkOwnershipDeleteContext.OptionalClientNoActionOrdersDbSet.SingleAsync()).TargetId.ShouldBe(targetId);
    (await checkOwnershipDeleteContext.SampleTargetsDbSet.CountAsync()).ShouldBe(1);
  }

  public static async Task OptionalNoActionAndClientSetNull_Should_NullTheForeignKey()
  {
    string connectionString = await CreateDatabaseAsync();
    await using (OwnershipDeleteContext ownershipDeleteContext = Create(connectionString))
    {
      await ownershipDeleteContext.Database.EnsureCreatedAsync();
      SampleTarget noActionSampleTarget = new() { Id = Guid.NewGuid() };
      SampleTarget setNullSampleTarget = new() { Id = Guid.NewGuid() };
      ownershipDeleteContext.SampleTargetsDbSet.Add(noActionSampleTarget);
      ownershipDeleteContext.SampleTargetsDbSet.Add(setNullSampleTarget);
      ownershipDeleteContext.OptionalNoActionOrdersDbSet.Add(new OptionalNoActionOrder { Id = Guid.NewGuid(), TargetId = noActionSampleTarget.Id });
      ownershipDeleteContext.OptionalClientSetNullOrdersDbSet.Add(new OptionalClientSetNullOrder { Id = Guid.NewGuid(), TargetId = setNullSampleTarget.Id });
      await ownershipDeleteContext.SaveChangesAsync();
      ownershipDeleteContext.ChangeTracker.Clear();
      SampleTarget trackedNoActionSampleTarget = await ownershipDeleteContext.SampleTargetsDbSet.SingleAsync(sampleTarget => sampleTarget.Id == noActionSampleTarget.Id);
      _ = await ownershipDeleteContext.OptionalNoActionOrdersDbSet.ToListAsync();
      ownershipDeleteContext.Remove(trackedNoActionSampleTarget);
      await ownershipDeleteContext.SaveChangesAsync();
      (await ownershipDeleteContext.OptionalNoActionOrdersDbSet.SingleAsync()).TargetId.ShouldBeNull();
    }

    await using (OwnershipDeleteContext ownershipDeleteContext = Create(connectionString))
    {
      OptionalClientSetNullOrder optionalClientSetNullOrder = await ownershipDeleteContext.OptionalClientSetNullOrdersDbSet.SingleAsync();
      SampleTarget sampleTarget = await ownershipDeleteContext.SampleTargetsDbSet.SingleAsync(trackedSampleTarget => trackedSampleTarget.Id == optionalClientSetNullOrder.TargetId);
      ownershipDeleteContext.Remove(sampleTarget);
      await ownershipDeleteContext.SaveChangesAsync();
      (await ownershipDeleteContext.OptionalClientSetNullOrdersDbSet.SingleAsync()).TargetId.ShouldBeNull();
    }
  }

  public static async Task OwnedLine_Should_DeleteOnRemoval_AndOwnerDeleteCascadesTheLine()
  {
    string connectionString = await CreateDatabaseAsync();
    Guid orderId = Guid.NewGuid();
    await SeedAsync(connectionString, Guid.NewGuid(), Guid.NewGuid(), orderId);

    await using (OwnershipDeleteContext ownershipDeleteContext = Create(connectionString))
    {
      SampleOrder sampleOrder = await ownershipDeleteContext.SampleOrdersDbSet.SingleAsync();
      sampleOrder.Lines.Remove(sampleOrder.Lines.Single());
      await ownershipDeleteContext.SaveChangesAsync();
    }

    await using (OwnershipDeleteContext ownershipDeleteContext = Create(connectionString))
    {
      SampleOrder sampleOrder = await ownershipDeleteContext.SampleOrdersDbSet.SingleAsync();
      sampleOrder.Lines.ShouldBeEmpty();
      sampleOrder.Lines.Add(new SampleLine { Sku = "again" });
      await ownershipDeleteContext.SaveChangesAsync();
      ownershipDeleteContext.Remove(sampleOrder);
      await ownershipDeleteContext.SaveChangesAsync();
    }

    await using OwnershipDeleteContext checkOwnershipDeleteContext = Create(connectionString);
    (await checkOwnershipDeleteContext.SampleOrdersDbSet.CountAsync()).ShouldBe(0);
    (await checkOwnershipDeleteContext.SampleOwnersDbSet.CountAsync()).ShouldBe(1);
  }

  public static async Task Move_Should_ReassignOrRollBack()
  {
    string connectionString = await CreateDatabaseAsync();
    Guid ownerId = Guid.NewGuid();
    Guid orderId = Guid.NewGuid();
    Guid otherOwnerId = Guid.NewGuid();
    await SeedAsync(connectionString, ownerId, Guid.NewGuid(), orderId);
    await using (OwnershipDeleteContext ownershipDeleteContext = Create(connectionString))
    {
      ownershipDeleteContext.SampleOwnersDbSet.Add(new SampleOwner { Id = otherOwnerId, Note = "other" });
      await ownershipDeleteContext.SaveChangesAsync();
      await ownershipDeleteContext.Database.ExecuteSqlAsync($"UPDATE orders SET \"OwnerId\" = {otherOwnerId} WHERE \"Id\" = {orderId}");
    }

    await using (OwnershipDeleteContext ownershipDeleteContext = Create(connectionString))
    {
      (await ownershipDeleteContext.SampleOrdersDbSet.SingleAsync()).OwnerId.ShouldBe(otherOwnerId);
      await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction dbContextTransaction =
        await ownershipDeleteContext.Database.BeginTransactionAsync();
      Guid missingOwnerId = Guid.NewGuid();
      await Should.ThrowAsync<PostgresException>(() =>
        ownershipDeleteContext.Database.ExecuteSqlAsync($"UPDATE orders SET \"OwnerId\" = {missingOwnerId} WHERE \"Id\" = {orderId}"));
      await dbContextTransaction.RollbackAsync();
    }

    await using OwnershipDeleteContext checkOwnershipDeleteContext = Create(connectionString);
    (await checkOwnershipDeleteContext.SampleOrdersDbSet.SingleAsync()).OwnerId.ShouldBe(otherOwnerId);
  }

  public static async Task DirectOwnerDelete_Should_LeaveTheOrder()
  {
    string connectionString = await CreateDatabaseAsync();
    Guid ownerId = Guid.NewGuid();
    await SeedAsync(connectionString, ownerId, Guid.NewGuid(), Guid.NewGuid());
    await using OwnershipDeleteContext ownershipDeleteContext = Create(connectionString);
    await Should.ThrowAsync<PostgresException>(() =>
      ownershipDeleteContext.Database.ExecuteSqlAsync($"DELETE FROM owners WHERE \"Id\" = {ownerId}"));
    (await ownershipDeleteContext.SampleOwnersDbSet.CountAsync()).ShouldBe(1);
    (await ownershipDeleteContext.SampleOrdersDbSet.CountAsync()).ShouldBe(1);
  }

  public static async Task Status_Should_NotDelete()
  {
    string connectionString = await CreateDatabaseAsync();
    await SeedAsync(connectionString, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
    await using OwnershipDeleteContext ownershipDeleteContext = Create(connectionString);
    SampleOrder sampleOrder = await ownershipDeleteContext.SampleOrdersDbSet.SingleAsync();
    sampleOrder.Note = "held";
    await ownershipDeleteContext.SaveChangesAsync();
    (await ownershipDeleteContext.SampleOrdersDbSet.CountAsync()).ShouldBe(1);
    (await ownershipDeleteContext.SampleOrdersDbSet.SingleAsync()).Note.ShouldBe("held");
  }

  private static async Task SeedAsync(
    string connectionString,
    [ExternalId("The test mints the owner key. It is not a product aggregate.")] Guid ownerId,
    [ExternalId("The test mints the target key. It is not a product aggregate.")] Guid targetId,
    [ExternalId("The test mints the order key. It is not a product aggregate.")] Guid orderId)
  {
    await using OwnershipDeleteContext ownershipDeleteContext = Create(connectionString);
    await ownershipDeleteContext.Database.EnsureCreatedAsync();
    ownershipDeleteContext.SampleOwnersDbSet.Add(new SampleOwner { Id = ownerId, Note = "open" });
    ownershipDeleteContext.SampleTargetsDbSet.Add(new SampleTarget { Id = targetId });
    ownershipDeleteContext.SampleOrdersDbSet.Add(new SampleOrder
    {
      Id = orderId,
      OwnerId = ownerId,
      TargetId = targetId,
      Note = "open",
      Lines = { new SampleLine { Sku = "sku" } },
    });
    await ownershipDeleteContext.SaveChangesAsync();
  }

  private static async Task<List<string>> ForeignKeysAsync(OwnershipDeleteContext ownershipDeleteContext) =>
    await ownershipDeleteContext.Database
      .SqlQuery<string>($"SELECT pg_get_constraintdef(oid) AS \"Value\" FROM pg_constraint WHERE contype = 'f'")
      .ToListAsync();

  private static async Task<string> CreateDatabaseAsync()
  {
    PostgresTestAvailability postgresTestAvailability = await AvailabilityLazy.Value;
    string databaseName = "own_" + Guid.NewGuid().ToString("N");
    string createDatabase = "CREATE DATABASE \"" + databaseName + "\"";
    await using (OwnershipDeleteContext adminOwnershipDeleteContext = Create(postgresTestAvailability.AdminConnectionString))
    {
      await adminOwnershipDeleteContext.Database.ExecuteSqlRawAsync(createDatabase);
    }

    return new NpgsqlConnectionStringBuilder(postgresTestAvailability.AdminConnectionString)
    {
      Database = databaseName,
      Pooling = false,
    }.ConnectionString;
  }

  private static OwnershipDeleteContext Create(string connectionString) =>
    new(new DbContextOptionsBuilder<OwnershipDeleteContext>().UseNpgsql(connectionString).Options);
}

internal sealed class OwnershipDeleteContext : DbContext
{
  public OwnershipDeleteContext(DbContextOptions<OwnershipDeleteContext> dbContextOptions) : base(dbContextOptions) { }

  public DbSet<SampleOwner> SampleOwnersDbSet => Set<SampleOwner>();

  public DbSet<SampleTarget> SampleTargetsDbSet => Set<SampleTarget>();

  public DbSet<SampleOrder> SampleOrdersDbSet => Set<SampleOrder>();

  public DbSet<OptionalNoActionOrder> OptionalNoActionOrdersDbSet => Set<OptionalNoActionOrder>();

  public DbSet<OptionalClientNoActionOrder> OptionalClientNoActionOrdersDbSet => Set<OptionalClientNoActionOrder>();

  public DbSet<OptionalClientSetNullOrder> OptionalClientSetNullOrdersDbSet => Set<OptionalClientSetNullOrder>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    ArgumentNullException.ThrowIfNull(modelBuilder);
    base.OnModelCreating(modelBuilder);
    modelBuilder.Entity<SampleOwner>(sampleOwnerEntityTypeBuilder =>
    {
      sampleOwnerEntityTypeBuilder.ToTable("owners");
      sampleOwnerEntityTypeBuilder.HasKey(sampleOwner => sampleOwner.Id);
      sampleOwnerEntityTypeBuilder.Property(sampleOwner => sampleOwner.Id).ValueGeneratedNever();
    });
    modelBuilder.Entity<SampleTarget>(sampleTargetEntityTypeBuilder =>
    {
      sampleTargetEntityTypeBuilder.ToTable("targets");
      sampleTargetEntityTypeBuilder.HasKey(sampleTarget => sampleTarget.Id);
      sampleTargetEntityTypeBuilder.Property(sampleTarget => sampleTarget.Id).ValueGeneratedNever();
    });
    modelBuilder.Entity<SampleOrder>(sampleOrderEntityTypeBuilder =>
    {
      sampleOrderEntityTypeBuilder.ToTable("orders");
      sampleOrderEntityTypeBuilder.HasKey(sampleOrder => sampleOrder.Id);
      sampleOrderEntityTypeBuilder.Property(sampleOrder => sampleOrder.Id).ValueGeneratedNever();
      sampleOrderEntityTypeBuilder.HasOne<SampleOwner>().WithMany().HasForeignKey(sampleOrder => sampleOrder.OwnerId).IsRequired().OnDelete(DeleteBehavior.Restrict);
      sampleOrderEntityTypeBuilder.HasOne<SampleTarget>().WithMany().HasForeignKey(sampleOrder => sampleOrder.TargetId).IsRequired().OnDelete(DeleteBehavior.NoAction);
      sampleOrderEntityTypeBuilder.OwnsMany(sampleOrder => sampleOrder.Lines, sampleLineOwnedNavigationBuilder =>
      {
        sampleLineOwnedNavigationBuilder.ToTable("lines");
        sampleLineOwnedNavigationBuilder.WithOwner().HasForeignKey("OrderId");
        sampleLineOwnedNavigationBuilder.Property<Guid>("OrderId");
        sampleLineOwnedNavigationBuilder.HasKey("OrderId", nameof(SampleLine.Sku));
      });
    });
    MapOptional<OptionalNoActionOrder>(modelBuilder, "optional_no_action", DeleteBehavior.NoAction);
    MapOptional<OptionalClientNoActionOrder>(modelBuilder, "optional_client_no_action", DeleteBehavior.ClientNoAction);
    MapOptional<OptionalClientSetNullOrder>(modelBuilder, "optional_client_set_null", DeleteBehavior.ClientSetNull);
  }

  private static void MapOptional<TOrder>(ModelBuilder modelBuilder, string table, DeleteBehavior deleteBehavior)
    where TOrder : class, IOptionalOrder
  {
    modelBuilder.Entity<TOrder>(tOrderEntityTypeBuilder =>
    {
      tOrderEntityTypeBuilder.ToTable(table);
      tOrderEntityTypeBuilder.HasKey(tOrder => tOrder.Id);
      tOrderEntityTypeBuilder.Property(tOrder => tOrder.Id).ValueGeneratedNever();
      tOrderEntityTypeBuilder.HasOne<SampleTarget>().WithMany().HasForeignKey(tOrder => tOrder.TargetId).IsRequired(false).OnDelete(deleteBehavior);
    });
  }
}

internal interface IOptionalOrder
{
  [ExternalId("The test mints the key. It is not a product aggregate.")]
  Guid Id { get; }

  [ExternalId("The test mints the target key. It is not a product aggregate.")]
  Guid? TargetId { get; }
}

internal sealed class SampleOwner
{
  [ExternalId("The test mints the key. It is not a product aggregate.")]
  public Guid Id { get; set; }

  public string Note { get; set; } = "";
}

internal sealed class SampleTarget
{
  [ExternalId("The test mints the key. It is not a product aggregate.")]
  public Guid Id { get; set; }
}

internal sealed class SampleLine
{
  public string Sku { get; set; } = "";
}

internal sealed class SampleOrder
{
  [ExternalId("The test mints the key. It is not a product aggregate.")]
  public Guid Id { get; set; }

  [ExternalId("The test mints the owner key. It is not a product aggregate.")]
  public Guid OwnerId { get; set; }

  [ExternalId("The test mints the target key. It is not a product aggregate.")]
  public Guid TargetId { get; set; }

  public string Note { get; set; } = "";

  public List<SampleLine> Lines { get; } = [];
}

internal sealed class OptionalNoActionOrder : IOptionalOrder
{
  [ExternalId("The test mints the key. It is not a product aggregate.")]
  public Guid Id { get; set; }

  [ExternalId("The test mints the target key. It is not a product aggregate.")]
  public Guid? TargetId { get; set; }
}

internal sealed class OptionalClientNoActionOrder : IOptionalOrder
{
  [ExternalId("The test mints the key. It is not a product aggregate.")]
  public Guid Id { get; set; }

  [ExternalId("The test mints the target key. It is not a product aggregate.")]
  public Guid? TargetId { get; set; }
}

internal sealed class OptionalClientSetNullOrder : IOptionalOrder
{
  [ExternalId("The test mints the key. It is not a product aggregate.")]
  public Guid Id { get; set; }

  [ExternalId("The test mints the target key. It is not a product aggregate.")]
  public Guid? TargetId { get; set; }
}
