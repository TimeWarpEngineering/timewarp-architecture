# RR-tests-02 by grok-4.7 (reviewer-grok)

I'll judge only RR-tests-02 against the review standard, the finding, and the cited code.

The finding claims Docker-down tests fail instead of skipping, and that a skip still counts as passed. I'll read the cited helpers and call sites next.

RR-tests-02 Uphold

Trigger holds. With no `PostgresDbOptions__ConnectionString` or `ConnectionStrings__postgres-db`, `ResolveAsync` builds a `PostgreSqlBuilder` (`postgres-test-availability.cs:97-101`). Testcontainers 4.17.0 `PostgreSqlBuilder.Build` calls `Validate`, and `AbstractBuilder.Validate` throws `DockerUnavailableException` when every endpoint provider's ping failed. That type is `sealed` and extends `Exception` only. The filter at `postgres-test-availability.cs:77-82` accepts `DockerApiException`, `DockerContainerNotFoundException`, `HttpRequestException`, `TimeoutException`, and `IOException`, so this exception leaves `ResolveAsync`. `IsAvailable`, `SetupOnce`, and `PostgresWebHost.CreateDatabaseAsync` then fail the test. A set connection string returns at lines 67-69 and never touches Docker, which is the boundary the finding states. Design at line 11 says an interactive host soft-skips.

Impact holds on a second, separate path. Those five types set `SkipReason` and return. Callers such as `EfPrincipalStoreFactory.IsAvailable` (`ef-principal-store-contract-tests.cs:29-37`) and `EfPaymentStateDatabase.IsAvailable` print `[SKIP]` and return false off CI; the test methods then `return` (`ef-payment-state-tests.cs:131-134`, `EfFixture.ShouldSkip` at line 87). Jaribu 1.0.0-beta.25 records `TestNodeState.Skipped` only for `[Skip]` or a tag filter, both chosen before the method runs. A `Task` that finishes with no exception is `TestNodeState.Passed`. The database assertions never run.

Checked and left standing: CI still throws `InvalidOperationException` on a real `SkipReason`. `PostgresWebHost` already throws for that result (`postgres-web-host.cs:42-45`), so it is not a false pass. A ping failure is stored as `DockerUnavailableException` and does not escape as `HttpRequestException`, so the filter cannot see the inner exception. `[Skip("…")]` cannot express a Docker check made at run time.

The remedy matches that split. Delete the return-as-success branches so a missing database fails with the existing "set the connection string or enable Docker" text, as `PostgresWebHost` already does for a caught failure. `DockerUnavailableException` already fails the run. Keeping a soft skip needs a Jaribu result the runner can record, which it does not have for a decision made inside the test.

Status: complete
