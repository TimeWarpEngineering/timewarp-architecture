# RR-slices-03 by grok-4.7 (reviewer-grok)

I'll judge only RR-slices-03 against the review standard, the finding text, and the cited code. Reading those sources first.

The finding claims a concurrent profile save becomes a server error. I'll read the cited store, handler, and avatar code, plus how sibling stores treat the same exception.

RR-slices-03 Uphold
Two overlapping profile saves on the Postgres store can end in an unhandled server error. The row that commits is left intact.

`Profile` is an aggregate root (`goldens/domain-model/profiles/profile.g.cs`), so `AggregateVersionConvention` marks `Version` as a concurrency token and `AggregateDbContext.IncrementModifiedVersions` bumps it on every modified save. `EfProfileStore.UpdateAsync` (`ef-profile-store-infrastructure.cs:98-125`) loads that tracked row, copies the six form fields, and calls `SaveChangesAsync` with no catch. `UpdateProfile.Handler` (`update-profile-handler-application.cs:100` and `:106`) does not catch it either. The Postgres retry policy's Design says `DbUpdateConcurrencyException` is not retried. Nothing in the profile feature, the mediator pipeline, or `UseExceptionHandler` maps it, so it becomes a 500 (the developer page in Development, an empty 500 otherwise).

The trigger is produced. The contract is a full replacement of the signed-in profile (`profile.update`, every field of `IProfileDetails`, no client version). Two tabs or devices each send their own PUT. Both loads can see the same `Version`. The first `UPDATE … WHERE Version = <loaded>` commits. The second matches no row. EF Core 11.0.1 (`AffectedCountModificationCommandBatch`) throws `DbUpdateConcurrencyException` whenever the affected count is not 1. A save that changes nothing relative to the row it loaded does not write, so it does not throw. Any save that does change a field can.

No data is damaged. The losing statement rolls back. The command already carries every profile field, so last-write-wins by reloading and copying those fields is a sound result, and a 409 like the settings store is the other sound result. One retry must reload. Replaying the same tracked save fails again, and a third writer can still lose.

The same uncaught exception is real for avatar delete. `ProfileAvatar` is a row, not an aggregate, so it has no version token. `DeleteAsync` (`ef-profile-avatar-store-infrastructure.cs:92-104`) loads, removes, and saves. If both deletes load the row and one commits, the other's `DELETE` affects 0 rows and throws. A delete that loads after the row is gone returns without saving. Concurrent avatar updates last-write-win and do not throw.

`InMemoryProfileStore.UpdateAsync` replaces the dictionary entry and does not throw. That is the no-connection-string store. The default template turns Postgres on, and the finding cites the EF store.

Feedback, site settings, and the principal store translate this exception. The agent-link store catches it only in `RecordDelegatedUseAsync`. `UpdateAsync` there does not. That comparison is broader than the code. It does not change the profile trigger, the 500, or the remedy. A store test with two contexts saving one profile is the right recurrence check.

Status: complete
