# RR-identity-01 by grok-4.7 (reviewer-grok)

I'll judge only RR-identity-01 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The claim is that a merge drops the source account's roles and can leave a site with no usable administrator. I'll read the merge, role-claim, and last-administrator paths in the master checkout.

RR-identity-01 Uphold

The merge leaves the source principal's role rows where they are, and the greenfield path can finish with no account that can still sign in as administrator.

Both `MergePrincipalAsync` implementations re-parent active credentials, copy the source display name only when the target's is blank, raise the target trust tier, and set `MergedIntoPrincipalId`. That is `ef-principal-store-infrastructure.cs:334-353` and `in-memory-principal-store.cs:298-319`. Neither method reads `PrincipalRoleAssignment` or `InMemoryPrincipalRoleStore`. `IPrincipalStore`'s Design region lists those same fields and stops there. Roles live in `IPrincipalRoleStore`, and the handlers that call merge never touch that store.

The trigger is produced with the shipped defaults. The first passkey registration calls `TryClaimFirstAdministratorAsync` (`complete-passkey-registration-handler-application.cs:147`) and stores Administrator and Member. A later Microsoft 365 sign-in creates a second principal and calls the same claim (`entra-ticket-processor-application.cs:213-261`). The claim returns false when any Administrator assignment exists (`ef-principal-role-store-infrastructure.cs:105-113`; the in-memory role store does the same at `in-memory-principal-role-store-application.cs:66-71`). It does not look at `IsActive`. `Authentication:BootstrapAdministratorPrincipalIds` is `[]` in `appsettings.json`, and `PasskeyAudience` defaults to `Anyone`, so `AddPasskeyProblemAsync` allows a Member. Settings shows "Add an existing passkey" next to Create. `CompleteAddExistingPasskey` requires `credential.manage.self`, which Member has through `RolePermissionSeed.SelfServicePermissions`, and line 137 merges the passkey account into the caller. `EntraAccountLinker` line 166 is the same store call.

After that save the source `IsActive` is false (`principal.cs:54` and `:138-155`). Cookie validation rejects it (`web-server-authentication.cs:146-152`), and its active credentials now belong to the caller, whose stored roles are empty, so effective roles stay Member (`effective-roles-resolver-application.cs:55-57` and `:102-103`). A later claim still sees the retired Administrator row. `SetPrincipalRoles` is the only last-administrator check (`set-principal-roles-handler-application.cs:81-89`), and this path never calls it.

Refusing the merge when the source holds a stored role the caller lacks is the right smallest fix. It sits in the two callers, which can see `IPrincipalRoleStore`, and it stops the lockout. Lines 374-381 delete the source chat key in that same save. Moving role rows remains a sound alternative through the role store. A merge whose source is the only administrator, against both principal stores, would lock the rule in.

A merge into an account that already holds Administrator, or a site with a configured bootstrap id, keeps a usable administrator. The finding says "can", and the empty-deployment path has neither.

Status: complete
