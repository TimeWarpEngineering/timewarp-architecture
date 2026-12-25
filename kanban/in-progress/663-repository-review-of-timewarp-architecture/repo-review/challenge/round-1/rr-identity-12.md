# RR-identity-12 by grok-4.7 (reviewer-grok)

I'll judge only RR-identity-12 against the review standard, the finding, and the cited code. Reading those sources first.

The index row points at the identity boundary note. I'll read that section and the cited store code next.

The nine copies are not one method. I'll read each matcher and what the catch does with a hit.

RR-identity-12 Revise

The cited method is real. `EfPrincipalStore.IsUniqueViolation` at `source/container-apps/web/features/identity/ef-principal-store-infrastructure.cs:463-479` walks the exception chain and returns true when `GetType().FullName + " " + Message` contains `23505` or `unique`. Eight other private copies exist, so the count of nine holds. No test fabricates that text. The stores run on Npgsql (`web-infrastructure.csproj` references `Npgsql.EntityFrameworkCore.PostgreSQL`; feedback tests call `UseNpgsql`). `EfCreditLedger` already compares `PostgresException.SqlState` to `PostgresErrorCodes.UniqueViolation` at `ef-credit-ledger-infrastructure.cs:147-148`.

The copies are two predicates. Role (`ef-role-store-infrastructure.cs:122`), agent link (`:158`), profile (`:128`), avatar (`:107`), site settings (`:121`), and protected secret (`:153`) match the principal store. Feedback (`ef-feedback-store-infrastructure.cs:215-220`) and feedback attachment (`ef-feedback-attachment-store-infrastructure.cs:146-151`) read only `InnerException.Message` and match `23505` or `duplicate key`. A message that contains `unique` and neither of those strings is a duplicate for seven stores only.

A hit is not one user-facing duplicate. Principal, credential, role, profile, site settings, and agent-link adds, plus both feedback adds, throw `InvalidOperationException` (`already exists`, `same handle`, or `already linked`). `RequestAgentHumanLink` maps that to 409. Avatar save (`ef-profile-avatar-store-infrastructure.cs:71-88`) and protected-secret set (`ef-protected-secret-store-infrastructure.cs:84-98`) overwrite the row that won the race. Feedback `UpdateAsync` (`:196-198`) returns false, the same result as a concurrency conflict. No error whose text contains `unique` and whose SQL state is not `23505` showed up in these files.

The shared helper is the right remedy, with the word checks left out. `PostgresRetryPolicy` is the place for it. The helper has to walk to `PostgresException`, because `SaveChanges` wraps that exception in `DbUpdateException`.

Corrected claim: Opportunity. Nine stores detect a duplicate row by searching exception text, using two predicates. Seven walk the chain for `23505` or `unique` in the type name plus the message. The two feedback stores read only the inner message for `23505` or `duplicate key`. Impact: an add hit becomes `InvalidOperationException` and often a 409; an avatar or protected-secret hit overwrites the winner; a feedback update hit returns false. Fix: one helper beside `PostgresRetryPolicy` that walks to `PostgresException` and tests `SqlState == PostgresErrorCodes.UniqueViolation`, then delete the nine copies. No test provider in this repo depends on the text match.

Status: complete
