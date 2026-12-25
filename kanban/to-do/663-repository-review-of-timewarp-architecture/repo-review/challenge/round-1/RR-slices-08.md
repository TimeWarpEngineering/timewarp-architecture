# RR-slices-08 by grok-4.7 (reviewer-grok)

I'll judge RR-slices-08 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding claims feedback storage has no per-account cap. I'll check the upload limits, what submit resets, and where the bytes land.

RR-slices-08 Revise

The missing cumulative cap is real. The written remedy does not impose one, and it cannot key the existing limiter by account.

Upload counts unlinked files for the signed-in principal and refuses the next file at `FeedbackAttachment.MaxPerItem` (`upload-feedback-attachment-handler-application.cs:108-113`). That cap and the size cap are `8` and `5 * 1024 * 1024` (`feedback-attachment-rules-contracts.cs:20-24`). `ReadAsync` returns 413 once the stream passes `MaxBytes` (`feedback-attachment-content-application.cs:40-42`). Submit refuses more than eight ids (`submit-feedback-handler-application.cs:116`). `TryLinkAsync` sets `FeedbackItemId` only on those ids (`ef-feedback-attachment-store-infrastructure.cs:84-88`), and `CountUnlinkedByOwnerAsync` counts rows whose `FeedbackItemId` is null (`:69-72`). A submit of the current eight therefore frees the pending cap, and the same account can upload eight more. `PendingLifetime` (24 hours) deletes only unlinked files, and only on a later upload (`upload-feedback-attachment-handler-application.cs:93-94`). Linked bytes stay. The handler's own Design says two concurrent uploads can pass the pending cap by a few files; each successful submit still links at most eight.

No store counts items or bytes per principal. `AbuseRateLimitingModule` partitions only registration, payment challenge, and Entra tenant lookup, all by remote IP, and every other path gets `GetNoLimiter` (`abuse-rate-limiting-module-server.cs:57-113`). `FeedbackFileSelf` is in `SelfServicePermissions` (`role-permission-seed-application.cs:37`), and Member, Developer, Operator, and Administrator all receive that list (`:71-83`). Upload and submit require that policy. Title and body are capped per write (200 and 8000); a reply is 4000. The number of items and replies is not. `IFeedbackStore.RemoveAsync` is the submit rollback, not a filer delete.

`appsettings.json:137-139` leaves `FeedbackAttachments:ConnectionString` empty. `PostgresDbModule` then registers `EfFeedbackAttachmentBlobStore` (`postgres-db-module-server.cs:127-130`), which writes the `Content` `byte[]` with no column maximum (`feedback-attachment-bytes-model.cs:23`). Eight files are 40 MiB in that table per filed item. A non-empty connection string sends the same bytes to Azure and still has no quota.

Trigger, constructed: one signed-in account repeats upload and submit. Nothing in the org's walks does that; the endpoints accept it.

The rate-limit remedy misses the impact. `UseRateLimiter` runs before `UseAuthentication` (`program.cs:318`, `:322`), and `ClientKey` is the remote address. Adding these routes to that module cannot key by account. A sliding window also leaves the stored total unbounded. `AgentChatAdmission` is the existing per-principal gate, and it likewise caps rate, not bytes.

Corrected claim: **Opportunity.** Nothing caps how much feedback one account keeps. Eight pending files of 5 MiB reset once those files are linked, every seeded product role may file, and the committed configuration stores the bytes in Postgres. After the principal is known, refuse another upload or submit once that account is past a fixed item count or byte total. A per-principal rate check can sit beside that cap; the pre-auth IP limiter cannot supply the account key. Recurrence: a test that the filing past the cap is refused.

Status: complete
