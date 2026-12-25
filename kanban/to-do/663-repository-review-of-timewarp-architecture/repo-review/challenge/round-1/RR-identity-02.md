# RR-identity-02 by grok-4.7 (reviewer-grok)

I'll judge only RR-identity-02 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding claims a passkey merge can attach a second active Microsoft 365 credential. I'll read the handler, the linker rule, and the store merge.

The linker refuses a second Microsoft 365 credential, and the passkey handler calls merge without that check. I'll confirm the store, sign-in, and Settings behavior.

RR-identity-02 Uphold

The passkey merge at `complete-add-existing-passkey-handler-application.cs:132-137` lists the source account's active credentials only to count them, then calls `MergePrincipalAsync`. It never reads credential types and never loads the caller's credentials. Both stores re-parent every active credential (`i-principal-store.cs:58-60`, `in-memory-principal-store.cs:298-308`, `ef-principal-store-infrastructure.cs:334-345`). The only unique key is `(CredentialType, Handle)` (`credential-entity-type-configuration-infrastructure.cs:86-87`), so two Entra rows with different handles can sit on one principal.

The one-active-Entra rule is real intent. `entra-account-linker-application.cs:14-16` states it and `RefuseIfCallerAlreadyHasEntraAsync` enforces it at the three linker paths (`:79`, `:118`, `:156`) through `CredentialRules.HoldsMicrosoft365` (`credential-rules-application.cs:21-22`). Task 229 requires at most one `EntraAccount` per principal and leaves multiple Entra credentials out of scope. The passkey handler's own Design region (`:6-9`) goes straight to merge.

The trigger is produced. Bootstrap of an unknown object id creates a new principal with an active Entra credential (`entra-ticket-processor-application.cs:213-230`). That person can add a passkey, or a passkey account can link one Microsoft 365 account. Settings shows "Add an existing passkey" whenever `CanAddPasskey` is true (`SettingsPage.razor:119-133`), including when Microsoft 365 is already linked. Two object ids in the trusted tenant are enough. Two tenants are only an example. The same handle cannot occur twice, and a revoked Entra row is not moved. Neither case blocks the two-active-handle merge.

After the merge, sign-in is by handle. An active match returns that credential's principal (`entra-ticket-processor-application.cs:114-137` and `:191-205`), so either Microsoft 365 account signs in to the surviving principal. `merge.cs:29-40` gives the Entra credential only to the source, and the target has none, so the contract test does not cover this case.

The Settings card does not assume a single slot: `CredentialList` renders `ActiveEntraAccounts` (`SettingsPage.razor:145`). Two rows would show, and Link stays hidden because `HoldsMicrosoft365` is true for any count. That does not remove the invariant break. `SettingsPage.razor.cs:30-31` says the task 229 card rules apply to the merged set.

The remedy is the right predicate: return `Microsoft365AlreadyLinked` only when both sides have an active Entra credential. Refusing whenever the source has one would block a legitimate merge onto a caller with no Entra credential. The handler's source list is only half of that check. The caller's active types still have to be loaded. Putting the same both-sides rule where every merge passes keeps the linker path and this path together. The store contract today promises to move every active credential, so that rule has to be an explicit refusal, not an assumption the store already makes.

ORACLE_RESULT: Done

Status: complete
