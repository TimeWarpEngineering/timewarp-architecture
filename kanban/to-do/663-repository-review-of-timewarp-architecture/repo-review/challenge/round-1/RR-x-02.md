# RR-x-02 by grok-4.7 (reviewer-grok)

I'll judge only RR-x-02 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The claim is that a lost commit reply is retried and then reported as failure for accounts, roles, links, and settings. I'll read the retry policy and those stores.

The stores catch a replay as “already exists” or a concurrency conflict. Next I’ll read the handlers that turn those exceptions into the reported failures.

RR-x-02 Uphold
The lost commit reply is a real retry, and each named caller reports that saved write as a failure.

`PostgresRetryPolicy.Configure` calls `EnableRetryOnFailure` (`postgres-retry-policy-infrastructure.cs:54`). Its Design says a restart or failover, including `dev db reset`, is retried, and that a single `SaveChanges` needs nothing (`:18-21`). `DbUpdateConcurrencyException` is not in that set (`:15-17`). The same replay is already stated for this policy: `EfPaymentReferenceStore` treats a committed first attempt as this call's own row (`ef-payment-reference-store-infrastructure.cs:21-28`), and `EfPrincipalRoleStore` states that a commit whose ack was lost is replayed (`ef-principal-role-store-infrastructure.cs:18-20`). No connection was dropped here. The path is the stores, the handlers, and those Design regions.

Passkey registration. `CompletePasskeyRegistration.Handler` saves the principal, then the credential (`complete-passkey-registration-handler-application.cs:126-140`). A replayed credential insert hits the primary key. `AddCredentialAsync` turns that unique violation into `InvalidOperationException` (`ef-principal-store-infrastructure.cs:176-190`). The handler maps every such exception to `CredentialAlreadyRegistered` (`:142-144`), whose text is "This passkey is already registered to an account" (`identity-problems-application.cs:50-54`), and returns before `TryClaimFirstAdministratorAsync` (`:147`). That claim assigns Administrator only when no principal holds it (`i-principal-role-store-application.cs:18-20`). The first account keeps the passkey and has no administrator row. The next registration that reaches the claim gets it. A lost ack on `AddPrincipalAsync` (`:63`) is the same class of failure one step earlier: the principal is stored and the exception is uncaught, so the request still fails and the claim still does not run.

New role. `CreateRole.Handler` mints a new `RoleId` and does not catch (`create-role-handler-application.cs:29-30`). `Role.Create` uses `RoleId.New()` (`role-domain.cs:52-55`). `AddAsync` maps the replayed primary key to an uncaught `InvalidOperationException` (`ef-role-store-infrastructure.cs:81-86`). `identity.roles` has no unique name (`PostgresDbContextModelSnapshot.cs:63-82`), and `Invariants` only requires a non-empty name (`role-domain.cs:140-141`). The role from the failed call remains. Sending the command again inserts a second row.

Role or link change. Both are aggregate roots with `Version` as a concurrency token (`PostgresDbContextModelSnapshot.cs:76-78` and `:155-157`). `AggregateDbContext.SaveChangesAsync` bumps that version once, before the strategy loop (`aggregate-db-context.cs:73-82`, `:264-284`). The replay's `UPDATE … WHERE Version = <old>` matches nothing. `EfRoleStore.UpdateAsync` (`:100`) and `EfAgentHumanLinkStore.UpdateAsync` (`:117`) do not catch `DbUpdateConcurrencyException`. `UpdateRole` and `ApproveAgentHumanLink` do not either. The saved change comes back as an unhandled server error. `RecordDelegatedUseAsync` does catch that exception; the cited update path does not.

Link request. `AddAsync` (`ef-agent-human-link-store-infrastructure.cs:59-66`) maps the replayed key to `InvalidOperationException`. `RequestAgentHumanLink.Handler` maps that to `AlreadyLinked` (`request-agent-human-link-handler-application.cs:69-71`), "A pending or approved link already exists" (`agent-link-problems-application.cs:43-47`). The pending row is the one this call just stored.

Site settings. `UpdateAsync` writes `Next(storedVersion)` with the old version as the concurrency token, and a zero-row replay becomes `ConcurrencyConflictException` (`ef-site-settings-store-infrastructure.cs:84-108`). `UpdateSiteSettings.Handler` returns 409 (`update-site-settings-handler-application.cs:99-103`). The problem says the settings were updated by someone else and tells the caller to reload (`site-settings-problems-application.cs:33-37`). The row already has this call's version, so a reload reads the saved settings.

The remedy matches the payment store and the first-admin store: after the replay, treat a row or version that this call wrote as success, and leave a different row as failure. That is what lets registration continue into the administrator claim. The payment store is the precedent for its own insert. These four stores still report the replay as failure. One helper shared with RR-slices-02 is the right place.

Status: complete
