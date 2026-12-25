# RR-slices-02 by grok-4.7 (reviewer-grok)

I'll judge only RR-slices-02 against the review standard, the finding's evidence, and the cited code.

The finding says a lost commit reply is retried and then reported as failure. I'll read the retry policy and the stores it names.

The retry loop is real. Next I’ll check whether each named caller turns that replay into the failure the finding describes.

RR-slices-02 Uphold
The lost-commit-ack path is real, and each named caller reports that saved write as a failure.

`EnableRetryOnFailure` installs `NpgsqlRetryingExecutionStrategy`. In EF Core 11.0.1, `StateManager.SaveChangesAsync` runs inside `ExecutionStrategy.ExecuteAsync` with `verifySucceeded` null. A transient exception is retried with no success check. `RelationalTransaction.CommitAsync` rethrows the driver exception. `NpgsqlException.IsTransient` is true when the inner exception is an `IOException`, `SocketException`, or `TimeoutException`, and `PostgresException` treats `57P01` (admin shutdown) as transient. A connection drop after the server commits and before the client reads the commit reply is that exception. The policy's Design names this class of failure (Postgres restart or failover, including `dev db reset`) and then says a single `SaveChanges` needs nothing. `23505` is not transient, so the replay's duplicate-key or concurrency failure leaves the strategy and reaches the store. `EfPaymentReferenceStore` (task 611) and `EfCreditLedger` already document that this same policy replays a statement whose first attempt committed.

Filing. `EfFeedbackStore.AddAsync` inserts a client-generated id. The replay hits the primary key, and the `23505` catch throws `InvalidOperationException` ("already exists"). `SubmitFeedback.Handler` does not catch that. `LinkAllOrRollBackAsync` never runs, so the committed item stays. The handler's Design says the filer always gets the id once the row is stored so a retry cannot file a duplicate. A second request calls `FeedbackItem.File` and inserts a new id.

Reply, note, status, and severity. `UpdateAsync` returns false on `DbUpdateConcurrencyException` or a duplicate `(item, sequence)` key. `AggregateDbContext.SaveChangesAsync` increments `Version` once, before the strategy loop, and `Version` is a concurrency token, so the replay's `UPDATE ... WHERE Version = <old>` matches nothing. All four handlers map false to `FeedbackProblems.Changed()` (409, "Someone else updated this feedback item"). Reply and status send mail only after `UpdateAsync` returns true, so the saved reply or status change sends none. The 409 tells the caller to reload and try again; a second post appends another entry because `FindAsync` now includes the one this call already stored.

Upload. `EfFeedbackAttachmentStore.AddAsync` throws the same "already exists" exception. `UploadFeedbackAttachment.Handler` catches every exception, deletes the blob, and rethrows. The attachment row stays, unlinked, so `CountUnlinkedByOwnerAsync` counts it until pending expiry. That is a row without bytes. `EfFeedbackAttachmentBlobStore`'s Design says a thrown insert never leaves that state.

Profile. `EfProfileStore.UpdateAsync` (`:125`) does not catch `DbUpdateConcurrencyException`. Nothing else in the web app maps that exception, so the saved profile comes back as an unhandled server error. The create path is different and is not the claim: `UpdateProfile.Handler` catches "already exists", re-finds, and updates.

The remedy matches code already in this repo and the EF API the null `verifySucceeded` argument is skipping: treat a duplicate of this call's id, or a stored row that already contains this call's entry, as success, or use `ExecuteInTransactionAsync` with `verifySucceeded`. The policy Design sentence that a single `SaveChanges` needs nothing is the text to correct.

Status: complete
