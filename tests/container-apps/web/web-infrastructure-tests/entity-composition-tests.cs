#region Purpose
// Verify identified order lines, aggregate concurrency and immutable ownership on PostgreSQL.
#endregion

namespace Ownership_Delete_Behavior_;

using static Restrict_And_NoAction;

internal sealed class Entity_Composition
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Entity_Composition>();

  public static async Task EntityChanges_Should_ValidateAndVersionOnlyTheOrder()
  {
    string connectionString = await CreateDatabaseAsync();
    await SeedAsync(connectionString, TeachingIds.TenantId.New(), TeachingIds.CustomerId.New(), TeachingIds.OrderId.New());
    TeachingIds.OrderLineId firstOrderLineId = TeachingIds.OrderLineId.New();
    TeachingIds.OrderLineId secondOrderLineId = TeachingIds.OrderLineId.New();
    await using TeachingOrdersContext teachingOrdersContext = CreateTeaching(connectionString);
    Teaching.Customer customer = await teachingOrdersContext.Set<Teaching.Customer>().SingleAsync();
    Teaching.Order order = await teachingOrdersContext.Set<Teaching.Order>().Include(trackedOrder => trackedOrder.OrderLines).SingleAsync();
    order.OrderLines.ShouldBeEmpty();
    Should.Throw<ArgumentException>(() => order.AddOrderLine(default, "empty", 0));
    order.AddOrderLine(firstOrderLineId, "one", 1);
    Should.Throw<InvalidOperationException>(() => order.AddOrderLine(firstOrderLineId, "duplicate", 2));
    order.AddOrderLine(secondOrderLineId, "two", 2);
    await teachingOrdersContext.SaveChangesAsync();
    order.Version.ShouldBe(1);
    order.EditOrderLine(firstOrderLineId, "", 3);
    await Should.ThrowAsync<DomainInvariantViolationException>(() => teachingOrdersContext.SaveChangesAsync());
    order.Version.ShouldBe(1);
    order.EditOrderLine(firstOrderLineId, "edited", 3);
    order.EditOrderLine(secondOrderLineId, "second", 1);
    await teachingOrdersContext.SaveChangesAsync();
    order.Version.ShouldBe(2);
    customer.Version.ShouldBe(0);

    await using TeachingOrdersContext reloadTeachingOrdersContext = CreateTeaching(connectionString);
    Teaching.Order loadedOrder = await reloadTeachingOrdersContext.Set<Teaching.Order>().Include(trackedOrder => trackedOrder.OrderLines).SingleAsync();
    loadedOrder.InPositionOrder().Select(orderLine => orderLine.Id).ShouldBe(new[] { secondOrderLineId, firstOrderLineId });
    loadedOrder.InPositionOrder().Last().Sku.ShouldBe("edited");
    loadedOrder.RemoveOrderLine(secondOrderLineId);
    await reloadTeachingOrdersContext.SaveChangesAsync();
    await using TeachingOrdersContext checkTeachingOrdersContext = CreateTeaching(connectionString);
    (await checkTeachingOrdersContext.Set<Teaching.Order>().SingleAsync()).Version.ShouldBe(3);
    (await checkTeachingOrdersContext.Set<Teaching.Customer>().SingleAsync()).Version.ShouldBe(0);
    (await checkTeachingOrdersContext.Set<Teaching.OrderLine>().SingleAsync()).Id.ShouldBe(firstOrderLineId);
  }

  public static async Task StaleOrder_Should_RollBackLineChanges()
  {
    string connectionString = await SeedOrdersWithLinesAsync();
    await using TeachingOrdersContext firstTeachingOrdersContext = CreateTeaching(connectionString);
    await using TeachingOrdersContext secondTeachingOrdersContext = CreateTeaching(connectionString);
    Teaching.Order winnerOrder = await firstTeachingOrdersContext.Set<Teaching.Order>().Include(trackedOrder => trackedOrder.OrderLines).SingleAsync(trackedOrder => trackedOrder.Note == "open");
    Teaching.Order staleOrder = await secondTeachingOrdersContext.Set<Teaching.Order>().Include(trackedOrder => trackedOrder.OrderLines).SingleAsync(trackedOrder => trackedOrder.Note == "open");
    winnerOrder.EditOrderLine(winnerOrder.OrderLines.Single().Id, "winner", 1);
    await firstTeachingOrdersContext.SaveChangesAsync();
    staleOrder.AddOrderLine(TeachingIds.OrderLineId.New(), "loser", 2);
    staleOrder.EditOrderLine(staleOrder.OrderLines.Single(orderLine => orderLine.Position == 1).Id, "stale", 1);
    await Should.ThrowAsync<DbUpdateConcurrencyException>(() => secondTeachingOrdersContext.SaveChangesAsync());
    await using TeachingOrdersContext checkTeachingOrdersContext = CreateTeaching(connectionString);
    Teaching.Order savedOrder = await checkTeachingOrdersContext.Set<Teaching.Order>().Include(trackedOrder => trackedOrder.OrderLines).SingleAsync(trackedOrder => trackedOrder.Note == "open");
    savedOrder.OrderLines.Single().Sku.ShouldBe("winner");
    savedOrder.Version.ShouldBe(1);
  }

  public static async Task EntityOwner_Should_RejectMissingTrackingReparentAndInvalidForeignKeys()
  {
    string connectionString = await SeedOrdersWithLinesAsync();
    await using TeachingOrdersContext teachingOrdersContext = CreateTeaching(connectionString);
    Teaching.OrderLine orderLine = await teachingOrdersContext.Set<Teaching.OrderLine>().SingleAsync(trackedOrderLine => trackedOrderLine.Sku == "first");
    TeachingIds.OrderId originalOrderId = orderLine.OrderId;
    Teaching.Customer customer = await teachingOrdersContext.Set<Teaching.Customer>().SingleAsync();
    teachingOrdersContext.Entry(orderLine).Property(trackedOrderLine => trackedOrderLine.Position).CurrentValue = 5;
    (await Should.ThrowAsync<InvalidOperationException>(() => teachingOrdersContext.SaveChangesAsync())).Message.ShouldContain("Track the owning Order");
    customer.Version.ShouldBe(0);
    Teaching.Order otherOrder = await teachingOrdersContext.Set<Teaching.Order>().SingleAsync(trackedOrder => trackedOrder.Note == "other");
    teachingOrdersContext.Entry(orderLine).Property(trackedOrderLine => trackedOrderLine.OrderId).CurrentValue = otherOrder.Id;
    (await Should.ThrowAsync<InvalidOperationException>(() => teachingOrdersContext.SaveChangesAsync())).Message.ShouldContain("immutable");

    PostgresException reparentPostgresException = await Should.ThrowAsync<PostgresException>(() =>
      teachingOrdersContext.Database.ExecuteSqlAsync($"UPDATE \"OrderLine\" SET \"OrderId\" = {otherOrder.Id.Value} WHERE \"Id\" = {orderLine.Id.Value}"));
    reparentPostgresException.SqlState.ShouldBe(PostgresErrorCodes.CheckViolation);
    PostgresException unlinkPostgresException = await Should.ThrowAsync<PostgresException>(() =>
      teachingOrdersContext.Database.ExecuteSqlAsync($"UPDATE \"OrderLine\" SET \"OrderId\" = NULL WHERE \"Id\" = {orderLine.Id.Value}"));
    unlinkPostgresException.SqlState.ShouldBe(PostgresErrorCodes.CheckViolation);
    PostgresException missingPostgresException = await Should.ThrowAsync<PostgresException>(() =>
      teachingOrdersContext.Database.ExecuteSqlAsync($"INSERT INTO \"OrderLine\" (\"Id\", \"OrderId\", \"CustomerId\", \"Sku\", \"Position\", \"Version\") VALUES ({Guid.NewGuid()}, NULL, {customer.Id.Value}, 'missing', 0, 0)"));
    missingPostgresException.SqlState.ShouldBe(PostgresErrorCodes.NotNullViolation);
    PostgresException unknownPostgresException = await Should.ThrowAsync<PostgresException>(() =>
      teachingOrdersContext.Database.ExecuteSqlAsync($"INSERT INTO \"OrderLine\" (\"Id\", \"OrderId\", \"CustomerId\", \"Sku\", \"Position\", \"Version\") VALUES ({Guid.NewGuid()}, {Guid.NewGuid()}, {customer.Id.Value}, 'unknown', 0, 0)"));
    unknownPostgresException.SqlState.ShouldBe(PostgresErrorCodes.ForeignKeyViolation);
    await using TeachingOrdersContext checkTeachingOrdersContext = CreateTeaching(connectionString);
    (await checkTeachingOrdersContext.Set<Teaching.OrderLine>().SingleAsync(trackedOrderLine => trackedOrderLine.Id == orderLine.Id)).OrderId.ShouldBe(originalOrderId);
  }

  public static async Task ParentDeletes_Should_CascadeOnlyDownward()
  {
    foreach (string mode in new[] { "loaded", "unloaded", "bulk", "sql", "child" })
    {
      string connectionString = await SeedOrdersWithLinesAsync();
      await using TeachingOrdersContext teachingOrdersContext = CreateTeaching(connectionString);
      IQueryable<Teaching.Order> orders = teachingOrdersContext.Set<Teaching.Order>().Where(trackedOrder => trackedOrder.Note == "open");
      switch (mode)
      {
        case "bulk":
          await orders.ExecuteDeleteAsync();
          break;
        case "sql":
          await teachingOrdersContext.Database.ExecuteSqlRawAsync("DELETE FROM \"Order\" WHERE \"Note\" = 'open'");
          break;
        case "child":
          await teachingOrdersContext.Database.ExecuteSqlRawAsync("DELETE FROM \"OrderLine\" WHERE \"Sku\" = 'first'");
          break;
        default:
          Teaching.Order order = mode == "loaded" ? await orders.Include(trackedOrder => trackedOrder.OrderLines).SingleAsync() : await orders.SingleAsync();
          teachingOrdersContext.Remove(order);
          await teachingOrdersContext.SaveChangesAsync();
          break;
      }

      await using TeachingOrdersContext checkTeachingOrdersContext = CreateTeaching(connectionString);
      (await checkTeachingOrdersContext.Set<Teaching.Order>().CountAsync()).ShouldBe(mode == "child" ? 2 : 1);
      Teaching.Order otherOrder = await checkTeachingOrdersContext.Set<Teaching.Order>().SingleAsync(trackedOrder => trackedOrder.Note == "other");
      (await checkTeachingOrdersContext.Set<Teaching.OrderLine>().SingleAsync()).OrderId.ShouldBe(otherOrder.Id);
      (await checkTeachingOrdersContext.Set<Teaching.Customer>().CountAsync()).ShouldBe(1);
      (await checkTeachingOrdersContext.Set<Teaching.Tenant>().CountAsync()).ShouldBe(1);
    }
  }

  private static async Task<string> SeedOrdersWithLinesAsync()
  {
    string connectionString = await CreateDatabaseAsync();
    await using TeachingOrdersContext teachingOrdersContext = await OpenTeachingAsync(connectionString);
    TeachingIds.TenantId tenantId = TeachingIds.TenantId.New();
    TeachingIds.CustomerId customerId = TeachingIds.CustomerId.New();
    teachingOrdersContext.Add(Teaching.Tenant.Create(tenantId, "tenant"));
    teachingOrdersContext.Add(Teaching.Customer.Create(customerId, tenantId, "customer"));
    foreach (string note in new[] { "open", "other" })
    {
      Teaching.Order order = Teaching.Order.Create(TeachingIds.OrderId.New(), tenantId, customerId, note, new Teaching.Line(note));
      order.AddOrderLine(TeachingIds.OrderLineId.New(), note == "open" ? "first" : "other", 1);
      teachingOrdersContext.Add(order);
    }

    await teachingOrdersContext.SaveChangesAsync();
    return connectionString;
  }
}
