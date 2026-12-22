#region Purpose
// Automated coverage for AggregateDbContext: SaveChanges (Version increment, child→root gap,
// fail-closed missing Version) and the aggregate Version concurrency convention.
#endregion

#region Design
// Child_only_mutation_marks_root_modified_and_increments_version: Mutate only the owned child — root scalar properties stay unchanged.
// Config_only_root_without_dbset_gets_concurrency_token_and_access_mode: ConfigOnlyRoot has no DbSet<> property — it is only discovered via ApplyConfiguration, called AFTER base.OnModelCreating. This is exactly the ordering gap the old OnModelCreating-loop pin could miss; the model-finalizing convention always sees it.
#endregion

namespace AggregateDbContext_;

internal class SaveChanges_Hook
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SaveChanges_Hook>();

  public static async Task Root_only_modify_increments_version()
  {
    await using HarnessDbContext harnessDbContext = CreateDb();
    TestRoot testRoot = new(TestRootId.New(), "alpha");
    harnessDbContext.RootsDbSet.Add(testRoot);
    harnessDbContext.SaveChanges();
    testRoot.Version.ShouldBe(0);

    testRoot.Rename("beta");
    harnessDbContext.SaveChanges();

    testRoot.Version.ShouldBe(1);
  }

  public static async Task Child_only_mutation_marks_root_modified_and_increments_version()
  {
    await using HarnessDbContext harnessDbContext = CreateDb();
    TestRoot testRoot = new(TestRootId.New(), "alpha");
    testRoot.AddLine("first");
    harnessDbContext.RootsDbSet.Add(testRoot);
    harnessDbContext.SaveChanges();
    testRoot.Version.ShouldBe(0);

    testRoot.RewriteFirstLine("first-rewritten");
    harnessDbContext.ChangeTracker.DetectChanges();
    EntityState rootStateBeforeSaveEntityState = harnessDbContext.Entry(testRoot).State;
    rootStateBeforeSaveEntityState.ShouldBe(EntityState.Unchanged);

    harnessDbContext.SaveChanges();

    testRoot.Version.ShouldBe(1);
    testRoot.Lines.Single().Text.ShouldBe("first-rewritten");
  }

  public static async Task Adding_owned_child_after_initial_save_increments_root_version()
  {
    await using HarnessDbContext harnessDbContext = CreateDb();
    TestRoot testRoot = new(TestRootId.New(), "alpha");
    harnessDbContext.RootsDbSet.Add(testRoot);
    harnessDbContext.SaveChanges();
    testRoot.Version.ShouldBe(0);

    testRoot.AddLine("second");
    harnessDbContext.ChangeTracker.DetectChanges();
    harnessDbContext.Entry(testRoot).State.ShouldBe(EntityState.Unchanged);

    harnessDbContext.SaveChanges();

    testRoot.Version.ShouldBe(1);
    testRoot.Lines.Single().Text.ShouldBe("second");
  }

  public static async Task Deleting_owned_child_increments_root_version()
  {
    await using HarnessDbContext harnessDbContext = CreateDb();
    TestRoot testRoot = new(TestRootId.New(), "alpha");
    testRoot.AddLine("first");
    harnessDbContext.RootsDbSet.Add(testRoot);
    harnessDbContext.SaveChanges();
    testRoot.Version.ShouldBe(0);

    TestLine testLine = testRoot.Lines.Single();
    harnessDbContext.Entry(testLine).State = EntityState.Deleted;
    harnessDbContext.ChangeTracker.DetectChanges();
    harnessDbContext.Entry(testRoot).State.ShouldBe(EntityState.Unchanged);

    harnessDbContext.SaveChanges();

    testRoot.Version.ShouldBe(1);
  }

  public static async Task Child_only_mutation_runs_root_invariants()
  {
    await using HarnessDbContext harnessDbContext = CreateDb();
    TestRoot testRoot = new(TestRootId.New(), "alpha");
    testRoot.AddLine("first");
    harnessDbContext.RootsDbSet.Add(testRoot);
    harnessDbContext.SaveChanges();

    testRoot.BlankFirstLine();
    long versionBefore = testRoot.Version;

    Should.Throw<DomainInvariantViolationException>(() => harnessDbContext.SaveChanges());
    testRoot.Version.ShouldBe(versionBefore);
  }

  public static async Task Added_root_does_not_increment_version()
  {
    await using HarnessDbContext harnessDbContext = CreateDb();
    TestRoot testRoot = new(TestRootId.New(), "alpha");
    harnessDbContext.RootsDbSet.Add(testRoot);

    harnessDbContext.SaveChanges();

    testRoot.Version.ShouldBe(0);
  }

  public static async Task Missing_version_on_modified_root_fails_closed()
  {
    await using VersionlessDbContext versionlessDbContext = CreateVersionlessDb();
    RootWithoutVersion rootWithoutVersion = new() { RootWithoutVersionId = RootWithoutVersionId.New(), Name = "alpha" };
    versionlessDbContext.RootsDbSet.Add(rootWithoutVersion);
    versionlessDbContext.SaveChanges();

    rootWithoutVersion.Name = "beta";
    versionlessDbContext.Entry(rootWithoutVersion).State = EntityState.Modified;

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(() => versionlessDbContext.SaveChanges());
    invalidOperationException.Message.ShouldContain(nameof(IAggregateRoot));
    invalidOperationException.Message.ShouldContain(nameof(Entity<>.Version));
  }

  public static async Task Save_changes_async_increments_version_on_root_modify()
  {
    await using HarnessDbContext harnessDbContext = CreateDb();
    TestRoot testRoot = new(TestRootId.New(), "alpha");
    harnessDbContext.RootsDbSet.Add(testRoot);
    await harnessDbContext.SaveChangesAsync();

    testRoot.Rename("beta");
    await harnessDbContext.SaveChangesAsync();

    testRoot.Version.ShouldBe(1);
  }

  private static HarnessDbContext CreateDb()
  {
    DbContextOptions<HarnessDbContext> dbContextOptions = new DbContextOptionsBuilder<HarnessDbContext>()
      .UseInMemoryDatabase(Guid.NewGuid().ToString())
      .Options;
    return new HarnessDbContext(dbContextOptions);
  }

  private static VersionlessDbContext CreateVersionlessDb()
  {
    DbContextOptions<VersionlessDbContext> dbContextOptions = new DbContextOptionsBuilder<VersionlessDbContext>()
      .UseInMemoryDatabase(Guid.NewGuid().ToString())
      .Options;
    return new VersionlessDbContext(dbContextOptions);
  }
}

internal sealed class TestRoot : Entity<TestRootId>, IAggregateRoot
{
  public TestRoot([TypeStemIdentifier("EF Core binds this constructor parameter to Entity<TId>.Id by name")] TestRootId id, string name) : base(id)
  {
    Name = name;
  }

  public string Name { get; private set; }

  public List<TestLine> Lines { get; } = [];

  public void Rename(string name) => Name = name;

  public void AddLine(string text) => Lines.Add(new TestLine(text));

  public void RewriteFirstLine(string text) => Lines[0].Rewrite(text);

  public void BlankFirstLine() => Lines[0].Blank();

  private sealed class Invariants : AbstractValidator<TestRoot>
  {
    public Invariants()
    {
      RuleFor(testRoot => testRoot.Name).NotEmpty();
      RuleForEach(testRoot => testRoot.Lines).ChildRules
      (
        inlineValidator => inlineValidator.RuleFor(testLine => testLine.Text).NotEmpty()
      );
    }
  }
}

internal sealed class TestLine
{
  public TestLine(string text)
  {
    Text = text;
  }

  public string Text { get; private set; }

  public void Rewrite(string text) => Text = text;

  public void Blank() => Text = string.Empty;
}

internal sealed class RootWithoutVersion : IAggregateRoot
{
  public RootWithoutVersionId RootWithoutVersionId { get; set; }

  public string Name { get; set; } = null!;

  private sealed class Invariants : AbstractValidator<RootWithoutVersion>
  {
    public Invariants()
    {
      RuleFor(rootWithoutVersion => rootWithoutVersion.Name).NotEmpty();
    }
  }
}

internal sealed class HarnessDbContext : AggregateDbContext
{
  public HarnessDbContext(DbContextOptions<HarnessDbContext> dbContextOptions) : base(dbContextOptions) { }

  public DbSet<TestRoot> RootsDbSet => Set<TestRoot>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    base.OnModelCreating(modelBuilder);

    modelBuilder.Entity<TestRoot>
    (
      entityTypeBuilder =>
      {
        entityTypeBuilder.HasKey(testRoot => testRoot.Id);
        entityTypeBuilder.Property(testRoot => testRoot.Id).HasConversion(testRootId => testRootId.Value, value => TestRootId.From(value));
        entityTypeBuilder.Property(testRoot => testRoot.Version).IsConcurrencyToken();
        entityTypeBuilder.OwnsMany
        (
          testRoot => testRoot.Lines,
          ownedNavigationBuilder =>
          {
            ownedNavigationBuilder.WithOwner().HasForeignKey("RootId");
            ownedNavigationBuilder.Property<int>("Id");
            ownedNavigationBuilder.HasKey("Id");
            ownedNavigationBuilder.Property(testLine => testLine.Text).IsRequired();
          }
        );
      }
    );
  }
}

internal sealed class VersionlessDbContext : AggregateDbContext
{
  public VersionlessDbContext(DbContextOptions<VersionlessDbContext> dbContextOptions) : base(dbContextOptions) { }

  public DbSet<RootWithoutVersion> RootsDbSet => Set<RootWithoutVersion>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    base.OnModelCreating(modelBuilder);
    modelBuilder.Entity<RootWithoutVersion>().HasKey(rootWithoutVersion => rootWithoutVersion.RootWithoutVersionId);
    modelBuilder.Entity<RootWithoutVersion>().Property(rootWithoutVersion => rootWithoutVersion.RootWithoutVersionId)
      .HasConversion(rootWithoutVersionId => rootWithoutVersionId.Value, value => RootWithoutVersionId.From(value));
  }
}

internal class ConcurrencyConvention
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ConcurrencyConvention>();

  public static async Task Root_without_explicit_mapping_gets_concurrency_token_and_access_mode()
  {
    await using PlainRootDbContext plainRootDbContext = CreatePlainRootDb();

    IEntityType entityType = plainRootDbContext.Model.FindEntityType(typeof(PlainRoot))
      .ShouldNotBeNull("PlainRoot must be on the model even without an explicit mapping");

    IProperty versionProperty = entityType.FindProperty(nameof(Entity<>.Version)).ShouldNotBeNull();
    versionProperty.IsConcurrencyToken.ShouldBeTrue();
    versionProperty.GetPropertyAccessMode().ShouldBe(PropertyAccessMode.Property);
  }

  public static async Task Config_only_root_without_dbset_gets_concurrency_token_and_access_mode()
  {
    await using ConfigOnlyDbContext configOnlyDbContext = CreateConfigOnlyDb();

    IEntityType entityType = configOnlyDbContext.Model.FindEntityType(typeof(ConfigOnlyRoot))
      .ShouldNotBeNull("ConfigOnlyRoot must be on the model via ApplyConfiguration alone");

    IProperty versionProperty = entityType.FindProperty(nameof(Entity<>.Version)).ShouldNotBeNull();
    versionProperty.IsConcurrencyToken.ShouldBeTrue();
    versionProperty.GetPropertyAccessMode().ShouldBe(PropertyAccessMode.Property);
  }

  private static PlainRootDbContext CreatePlainRootDb()
  {
    DbContextOptions<PlainRootDbContext> dbContextOptions = new DbContextOptionsBuilder<PlainRootDbContext>()
      .UseInMemoryDatabase(Guid.NewGuid().ToString())
      .Options;
    return new PlainRootDbContext(dbContextOptions);
  }

  private static ConfigOnlyDbContext CreateConfigOnlyDb()
  {
    DbContextOptions<ConfigOnlyDbContext> dbContextOptions = new DbContextOptionsBuilder<ConfigOnlyDbContext>()
      .UseInMemoryDatabase(Guid.NewGuid().ToString())
      .Options;
    return new ConfigOnlyDbContext(dbContextOptions);
  }
}

internal sealed class PlainRoot : Entity<PlainRootId>, IAggregateRoot
{
  public PlainRoot([TypeStemIdentifier("EF Core binds this constructor parameter to Entity<TId>.Id by name")] PlainRootId id, string name) : base(id)
  {
    Name = name;
  }

#pragma warning disable RCS1170
  public string Name { get; private set; }
#pragma warning restore RCS1170

  private sealed class Invariants : AbstractValidator<PlainRoot>
  {
    public Invariants()
    {
      RuleFor(plainRoot => plainRoot.Name).NotEmpty();
    }
  }
}

internal sealed class PlainRootDbContext : AggregateDbContext
{
  public PlainRootDbContext(DbContextOptions<PlainRootDbContext> dbContextOptions) : base(dbContextOptions) { }

  public DbSet<PlainRoot> RootsDbSet => Set<PlainRoot>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    base.OnModelCreating(modelBuilder);
    modelBuilder.Entity<PlainRoot>(entityTypeBuilder =>
    {
      entityTypeBuilder.HasKey(plainRoot => plainRoot.Id);
      entityTypeBuilder.Property(plainRoot => plainRoot.Id).HasConversion(plainRootId => plainRootId.Value, value => PlainRootId.From(value));
    });
  }
}

internal sealed class ConfigOnlyRoot : Entity<ConfigOnlyRootId>, IAggregateRoot
{
  public ConfigOnlyRoot([TypeStemIdentifier("EF Core binds this constructor parameter to Entity<TId>.Id by name")] ConfigOnlyRootId id, string name) : base(id)
  {
    Name = name;
  }

#pragma warning disable RCS1170
  public string Name { get; private set; }
#pragma warning restore RCS1170

  private sealed class Invariants : AbstractValidator<ConfigOnlyRoot>
  {
    public Invariants()
    {
      RuleFor(configOnlyRoot => configOnlyRoot.Name).NotEmpty();
    }
  }
}

internal sealed class ConfigOnlyRootConfiguration : IEntityTypeConfiguration<ConfigOnlyRoot>
{
  public void Configure(EntityTypeBuilder<ConfigOnlyRoot> builder)
  {
    builder.HasKey(configOnlyRoot => configOnlyRoot.Id);
    builder.Property(configOnlyRoot => configOnlyRoot.Id).HasConversion(configOnlyRootId => configOnlyRootId.Value, value => ConfigOnlyRootId.From(value));
  }
}

internal sealed class ConfigOnlyDbContext : AggregateDbContext
{
  public ConfigOnlyDbContext(DbContextOptions<ConfigOnlyDbContext> dbContextOptions) : base(dbContextOptions) { }

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    base.OnModelCreating(modelBuilder);

    modelBuilder.ApplyConfiguration(new ConfigOnlyRootConfiguration());
  }
}
