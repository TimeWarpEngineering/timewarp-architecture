#region Purpose
// Abstract EF Core base that enforces the aggregate SaveChanges contract for every host context.
#endregion

#region Design
// Hosts (PostgresDbContext today; future api/grpc or spike contexts) inherit this type so the
// aggregate enforcement seam is not sealed inside a single product DbContext. Npgsql (and any other
// provider) stays host-only — this package references Microsoft.EntityFrameworkCore only.
// SaveChanges(Async) enforcement, two responsibilities per resolved Added/Modified IAggregateRoot,
// both before the base save executes:
//   1. DomainInvariantsGuard.EnsureValid — invalid aggregate state can never reach the store
//      regardless of which code path mutated it.
//   2. For Modified entries only: increment Entity{TId}.Version via the change-tracker's
//      PropertyEntry (EntityVersion.Next). This is the mechanism that makes the store-owned
//      concurrency token move; a private setter alone is never written by anything on its own.
// Child → root resolution closes the gap where mutating only a child/owned entity left the root
// Unchanged (so invariants + Version were skipped). Prefer FindOwnership / non-ownership FKs:
// resolve the principal via DependentToPrincipal.TargetEntry when present; when the host maps
// OwnsMany/OwnsOne with WithOwner and no CLR back-reference (DependentToPrincipal is null — the
// common template shape), match the FK values to a tracked entry of the principal entity type.
// Last resort: reference navigations targeting an IAggregateRoot. When the root is still Unchanged
// after a child change, mark it Modified so the concurrency token participates in the UPDATE.
// Concurrency-check wiring is now a one-party contract:
// ConfigureConventions is sealed here and always registers AggregateVersionConvention
// (same namespace, TimeWarp.Foundation.Persistence) before deferring to the new virtual
// OnConfigureConventions hook. That convention is an IModelFinalizingConvention — it runs after
// ALL host model configuration (OnModelCreating, ApplyConfigurationsFromAssembly, config-only
// aggregates with no DbSet property) and configures IsConcurrencyToken + PropertyAccessMode.Property
// on every mapped IAggregateRoot's Version property unconditionally. Forgetting the WHERE-clause
// half is no longer possible: hosts cannot reach ConfigureConventions to skip the registration —
// they customize their own conventions (e.g. PostgresDbContext's ConfigureTypedIdConventions) by
// overriding OnConfigureConventions instead, mirroring the same forget-base trap this replaces.
// Deleted aggregate roots are skipped — invariants and the concurrency token describe valid live
// state, not deletion. A deleted *child* still resolves to its live root so the root's Version
// moves with the aggregate change.
// IncrementModifiedVersions fails CLOSED and LOUD: IAggregateRoot is a standalone marker (nothing
// forces a concrete aggregate to also inherit Entity{TId}), so a Modified entry whose mapped model
// has no "Version" property, or one not typed long, throws a convention-pointing
// InvalidOperationException instead of letting EF's generic property-not-found message surface —
// mirrors DomainInvariantsGuard's fail-closed philosophy. AggregateVersionConvention only
// configures properties that already exist (skipping Version-less types there is harmless); the
// save path is the enforcement point, so silently skipping the increment would let a misdeclared
// root persist without ever moving its concurrency token.
// OnConfigureConventions: Hosts override this instead of (sealed here) to register their own
// conventions — e.g. PostgresDbContext's ConfigureTypedIdConventions. The aggregate Version
// concurrency convention is always registered first and cannot be skipped.
// ChangedAggregateRootEntries materializes before any State writes: setting a root to Modified
// mutates the change-tracker map and would invalidate a live Entries enumerator.
// An explicitly marked composition FK takes precedence over every other principal. Missing
// tracked owners and changes to the persisted owner fail before the save reaches the store.
// TryResolveOwnerEntry: Preferred legacy path: EF ownership metadata (OwnsOne / OwnsMany).
// TryResolveOwnerEntry: Non-owned children: walk FK principal end when present.
// TryResolveOwnerEntry: Last resort: a reference navigation already pointing at a tracked
// IAggregateRoot.
// ResolvePrincipalEntry: OwnsMany/OwnsOne mapped with WithOwner and no CLR back-reference leave
// DependentToPrincipal null. Match principal key values among tracked entries.
#endregion

namespace TimeWarp.Foundation.Persistence;

public abstract class AggregateDbContext : DbContext
{
  internal const string VersionPropertyName = nameof(Entity<>.Version);

  protected AggregateDbContext(DbContextOptions dbContextOptions) : base(dbContextOptions) { }

  public override int SaveChanges(bool acceptAllChangesOnSuccess)
  {
    List<EntityEntry> aggregateRootEntries = ChangedAggregateRootEntries();
    DomainInvariantsGuard.EnsureValid(aggregateRootEntries.Select(entityEntry => entityEntry.Entity));
    IncrementModifiedVersions(aggregateRootEntries);
    return base.SaveChanges(acceptAllChangesOnSuccess);
  }

  public override Task<int> SaveChangesAsync
  (
    bool acceptAllChangesOnSuccess,
    CancellationToken cancellationToken = default
  )
  {
    List<EntityEntry> aggregateRootEntries = ChangedAggregateRootEntries();
    DomainInvariantsGuard.EnsureValid(aggregateRootEntries.Select(entityEntry => entityEntry.Entity));
    IncrementModifiedVersions(aggregateRootEntries);
    return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
  }

  protected sealed override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
  {
    base.ConfigureConventions(configurationBuilder);
    configurationBuilder.Conventions.Add(_ => new AggregateVersionConvention());
    OnConfigureConventions(configurationBuilder);
  }

  protected virtual void OnConfigureConventions(ModelConfigurationBuilder modelConfigurationBuilder)
  {
  }

  private List<EntityEntry> ChangedAggregateRootEntries()
  {
    var trackedEntries = ChangeTracker.Entries().ToList();
    Dictionary<object, EntityEntry> roots = new(ReferenceEqualityComparer.Instance);

    foreach (EntityEntry entityEntry in trackedEntries)
    {
      if (entityEntry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
      {
        continue;
      }

      EntityEntry? rootEntityEntry = ResolveAggregateRootEntry(entityEntry);
      if (rootEntityEntry is null)
      {
        continue;
      }

      if (rootEntityEntry.State == EntityState.Deleted)
      {
        continue;
      }

      if (rootEntityEntry.State == EntityState.Unchanged)
      {
        rootEntityEntry.State = EntityState.Modified;
      }

      if (rootEntityEntry.State is EntityState.Added or EntityState.Modified)
      {
        roots.TryAdd(rootEntityEntry.Entity, rootEntityEntry);
      }
    }

    return roots.Values.ToList();
  }

  private static EntityEntry? ResolveAggregateRootEntry(EntityEntry entityEntry)
  {
    EntityEntry currentEntityEntry = entityEntry;
    HashSet<object> visited = new(ReferenceEqualityComparer.Instance);

    while (true)
    {
      if (!visited.Add(currentEntityEntry.Entity))
      {
        return null;
      }

      if (currentEntityEntry.Entity is IAggregateRoot)
      {
        return currentEntityEntry;
      }

      EntityEntry? ownerEntityEntry = TryResolveOwnerEntry(currentEntityEntry);
      if (ownerEntityEntry is null)
      {
        return null;
      }

      currentEntityEntry = ownerEntityEntry;
    }
  }

  private static EntityEntry? TryResolveOwnerEntry(EntityEntry entityEntry)
  {
    IForeignKey? compositionForeignKey = entityEntry.Metadata.GetForeignKeys()
      .SingleOrDefault(foreignKey => foreignKey["TimeWarp:Composition"] is true);
    if (compositionForeignKey is not null)
    {
      PropertyEntry ownerIdPropertyEntry = entityEntry.Property(compositionForeignKey.Properties.Single().Name);
      if (entityEntry.State != EntityState.Added && !Equals(ownerIdPropertyEntry.CurrentValue, ownerIdPropertyEntry.OriginalValue))
      {
        throw new InvalidOperationException($"Composition owner {ownerIdPropertyEntry.Metadata.Name} is immutable.");
      }

      return ResolvePrincipalEntry(entityEntry, compositionForeignKey)
        ?? throw new InvalidOperationException($"Track the owning {compositionForeignKey.PrincipalEntityType.ClrType.Name} before saving {entityEntry.Metadata.ClrType.Name}.");
    }

    IForeignKey? ownershipForeignKey = entityEntry.Metadata.FindOwnership();
    if (ownershipForeignKey is not null)
    {
      EntityEntry? ownerEntityEntry = ResolvePrincipalEntry(entityEntry, ownershipForeignKey);
      if (ownerEntityEntry is not null)
      {
        return ownerEntityEntry;
      }
    }

    foreach (IForeignKey foreignKey in entityEntry.Metadata.GetForeignKeys())
    {
      if (foreignKey.IsOwnership)
      {
        continue;
      }

      EntityEntry? principalEntityEntry = ResolvePrincipalEntry(entityEntry, foreignKey);
      if (principalEntityEntry is not null)
      {
        return principalEntityEntry;
      }
    }

    foreach (INavigation navigation in entityEntry.Metadata.GetNavigations())
    {
      if (navigation.IsCollection || !navigation.IsOnDependent)
      {
        continue;
      }

      EntityEntry? targetEntityEntry = entityEntry.Reference(navigation.Name).TargetEntry;
      if (targetEntityEntry?.Entity is IAggregateRoot)
      {
        return targetEntityEntry;
      }
    }

    return null;
  }

  private static EntityEntry? ResolvePrincipalEntry(EntityEntry dependentEntityEntry, IForeignKey foreignKey)
  {
    INavigation? toPrincipalNavigation = foreignKey.DependentToPrincipal;
    if (toPrincipalNavigation is not null)
    {
      EntityEntry? viaNavigationEntityEntry = dependentEntityEntry.Reference(toPrincipalNavigation.Name).TargetEntry;
      if (viaNavigationEntityEntry is not null)
      {
        return viaNavigationEntityEntry;
      }
    }

    IReadOnlyList<IProperty> foreignKeyProperties = foreignKey.Properties;
    IReadOnlyList<IProperty> principalKeyProperties = foreignKey.PrincipalKey.Properties;
    if (foreignKeyProperties.Count != principalKeyProperties.Count || foreignKeyProperties.Count == 0)
    {
      return null;
    }

    object[] foreignKeyValues = new object[foreignKeyProperties.Count];
    for (int index = 0; index < foreignKeyProperties.Count; index++)
    {
      PropertyEntry propertyEntry = dependentEntityEntry.Property(foreignKeyProperties[index].Name);
      object? value = propertyEntry.CurrentValue ?? propertyEntry.OriginalValue;
      if (value is null)
      {
        return null;
      }

      foreignKeyValues[index] = value;
    }

    Type principalClrType = foreignKey.PrincipalEntityType.ClrType;
    foreach (EntityEntry candidateEntityEntry in dependentEntityEntry.Context.ChangeTracker.Entries())
    {
      if (!principalClrType.IsInstanceOfType(candidateEntityEntry.Entity)
          && candidateEntityEntry.Metadata != foreignKey.PrincipalEntityType)
      {
        continue;
      }

      bool matches = true;
      for (int index = 0; index < principalKeyProperties.Count; index++)
      {
        object? principalValue = candidateEntityEntry.Property(principalKeyProperties[index].Name).CurrentValue;
        if (!Equals(principalValue, foreignKeyValues[index]))
        {
          matches = false;
          break;
        }
      }

      if (matches)
      {
        return candidateEntityEntry;
      }
    }

    return null;
  }

  private static void IncrementModifiedVersions(IEnumerable<EntityEntry> entries)
  {
    foreach (EntityEntry entityEntry in entries)
    {
      if (entityEntry.State != EntityState.Modified)
      {
        continue;
      }

      IProperty? versionMetadataProperty = entityEntry.Metadata.FindProperty(VersionPropertyName);
      if (versionMetadataProperty is null || versionMetadataProperty.ClrType != typeof(long))
      {
        throw new InvalidOperationException
        (
          $"'{entityEntry.Entity.GetType().Name}' implements IAggregateRoot but has no mapped 'long {VersionPropertyName}' property. " +
          "Aggregate roots must inherit Entity<TId> so Version is mapped by convention. See the Entity<TId> XML docs for a worked example."
        );
      }

      PropertyEntry versionPropertyEntry = entityEntry.Property(VersionPropertyName);
      versionPropertyEntry.CurrentValue = EntityVersion.Next((long)versionPropertyEntry.OriginalValue!);
    }
  }
}
