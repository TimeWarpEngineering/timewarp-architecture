# RR-slices-10 by grok-4.7 (reviewer-grok)

I'll judge only RR-slices-10 against the review standard, the finding's evidence, and the cited code.

The finding claims three copies of the same profile writes and five near-duplicate settings saves. I'll read those handlers and the store next.

The profile mutation list shows up in the update handler and the EF store. I'll compare the other settings handlers and any other create-if-missing path before judging the remedy.

RR-slices-10 Revise

Corrected claim. Opportunity. The six profile mutations are hand-copied in three places, and five single-field settings handlers repeat one save procedure. GetProfile and UploadProfileAvatar share one create-if-missing race. UpdateProfile uses another.

Trigger (produced). A postgres profile update runs the mutation list in the update handler and again in `EfProfileStore.UpdateAsync`. The handler's second list runs when `Add` throws because the row already exists. The five settings commands are shipped routes.

Evidence. The lists match and are only these three: `update-profile-handler-application.cs:57-69`, the race winner at `:86-98`, and `ef-profile-store-infrastructure.cs:111-123` (`Rename`, `SetEmail`, `SetLanguage`, `SetRegion`, `SetTheme`, then `EnableNotifications` or `DisableNotifications`). `InMemoryProfileStore.UpdateAsync` replaces the dictionary entry and has no fourth list. Profile properties use private setters (`goldens/domain-model/profiles/profile.g.cs:27-37`), so the EF store has to call the mutations. Create-if-missing that keeps the winner is `get-profile-handler-application.cs:78-99` and `upload-profile-avatar-handler-application.cs:69-96`. `UpdateProfile` (`update-profile-handler-application.cs:46-102`) applies the command before insert, and on a race applies it to the winner and calls `Update`. `Profile.Create` already requires its construction arguments, so a new constructor field fails the build at those call sites. The five settings handlers are the same load, unavailable, version check, one mutation, update, conflict map, and reload. Assistant name and AI key mode are 61 lines, assistant enabled is 62, and scope mode and scope instructions are 60. The three the raiser matched by name and size have the same body. Field checks sit in the domain methods (`NormalizeAssistantName`, `EnsureAiByokMode`, `EnsureScopeMode`, `NormalizeScopeInstructions`). `SetAssistantEnabled` only assigns. `EfSiteSettingsStore.UpdateAsync` snapshots and attaches the whole row (`ef-site-settings-store-infrastructure.cs:84-89`). `UpdateSiteSettings` adds policy checks and several mutations and is a separate procedure.

Impact. The three profile lists agree today, so the current model drops nothing. A mutation added on the handler and omitted in the store is returned from the detached instance (`ToResponse` at `update-profile-handler-application.cs:101` and `:109`) and left off the tracked row `SaveChanges` writes. The in-memory store would keep it. Invariants still pass when the previous stored value is valid, so there is no error. The settings cost is a procedure edit repeated in five handlers. A new setting is a new command.

Fix. Add `Profile.Apply` with the six scalar arguments. The domain must keep off `IProfileDetails`: `profile-domain.cs` and `profile-details-contracts.cs` both say the domain assembly cannot reference contracts. Call `Apply` from both handler sites and from `EfProfileStore.UpdateAsync`. Share the Get and Upload block that inserts defaults and, on a unique-key race, re-finds and keeps the winner. Keep `UpdateProfile`'s insert of the already-applied row, and its race path that applies again and updates. A store `GetOrCreate` that inserts defaults would add a second write on update and can expose the default row. For the five settings commands, one helper that loads, checks the version, runs the caller's mutation, saves, and maps `ConcurrencyConflictException`. Leave `UpdateSiteSettings` on its own path.

Recurrence. Required parameters on `Apply` make a new profile field a compile error at the three call sites. The settings helper does not. A new setting remains a new command.

Rationale. The duplication and the cited locations hold, including the three settings handlers the raiser had not opened. The original impact treats profile creation and the settings handlers as the same silent lost field. Creation is already compiler-checked, and the settings store does not re-list fields. `Profile.Apply(details)` points at the contract type the domain is forbidden to reference. One persisting `GetOrCreateAsync` for all three handlers collapses two race policies and changes `UpdateProfile` from one insert of the final values into an insert of defaults plus a later update.

ORACLE_RESULT: Done

Status: complete
