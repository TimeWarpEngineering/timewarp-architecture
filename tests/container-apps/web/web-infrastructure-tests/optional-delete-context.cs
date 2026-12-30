#region Purpose
// Hand-written comparison context for optional delete behaviors the generator does not emit.
#endregion

#region Design
// Optional NoAction and ClientSetNull stay off the teaching model. ClientNoAction is pinned by
// the generator test, and this context keeps that behavior beside the two excluded ones. The
// keys are minted by the test. They are not product aggregates.
#endregion

namespace Ownership_Delete_Behavior_;

internal sealed class OptionalDeleteContext : DbContext
{
  public OptionalDeleteContext(DbContextOptions<OptionalDeleteContext> dbContextOptions) : base(dbContextOptions) { }

  public DbSet<SampleTarget> SampleTargetsDbSet => Set<SampleTarget>();

  public DbSet<OptionalNoActionOrder> OptionalNoActionOrdersDbSet => Set<OptionalNoActionOrder>();

  public DbSet<OptionalClientNoActionOrder> OptionalClientNoActionOrdersDbSet => Set<OptionalClientNoActionOrder>();

  public DbSet<OptionalClientSetNullOrder> OptionalClientSetNullOrdersDbSet => Set<OptionalClientSetNullOrder>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    ArgumentNullException.ThrowIfNull(modelBuilder);
    base.OnModelCreating(modelBuilder);
    modelBuilder.Entity<SampleTarget>(sampleTargetEntityTypeBuilder =>
    {
      sampleTargetEntityTypeBuilder.ToTable("targets");
      sampleTargetEntityTypeBuilder.HasKey(sampleTarget => sampleTarget.Id);
      sampleTargetEntityTypeBuilder.Property(sampleTarget => sampleTarget.Id).ValueGeneratedNever();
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

internal sealed class SampleTarget
{
  [ExternalId("The test mints the key. It is not a product aggregate.")]
  public Guid Id { get; set; }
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
