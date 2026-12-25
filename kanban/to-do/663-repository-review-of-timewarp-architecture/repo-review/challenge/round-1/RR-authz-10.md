# RR-authz-10 by grok-4.7 (reviewer-grok)

I'll judge only RR-authz-10 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding claims `DeleteForPrincipalAsync` is unused product code. I'll check the method, its callers, and the retirement path in the master tree.

The method is only named in a few places. I'll read those call sites, the merge delete, and whether any retirement path is supposed to use it.

RR-authz-10 Uphold

Trigger (produced). `IUserChatTarget.DeleteForPrincipalAsync` is declared at `user-chat-target-application.cs:39` and implemented at `:232-250`. A search of the master tree finds those two sites, the test `Delete_Removes_Only_That_Users_Row` (`user-chat-target-tests.cs:175`), and the `FixedKeys` fake (`list-user-chat-target-models-tests.cs:129`). Product handlers call `GetStatusAsync`, `SetAsync`, `ClearAsync`, and `ReadAsync`. `ClearUserChatTarget.Handler` calls `ClearAsync` (`clear-user-chat-target-handler-application.cs:40-42`).

Retirement is merge. `CompleteAddExistingPasskey` (`complete-add-existing-passkey-handler-application.cs:137`) and `EntraAccountLinker` (`entra-account-linker-application.cs:166`) call `MergePrincipalAsync`. The linker Design says that save deletes the chat-target row and the linker leaves it there. `EfPrincipalStore.MergePrincipalAsync` removes `UserChatTargetNames.NameFor(source)` in the same `SaveChanges` as the principals and credentials (`ef-principal-store-infrastructure.cs:374-385`). Its Design says that one save includes the row. Skip-mode registers `UnavailableProtectedSecretStore` (`StorageAvailable` false) with `InMemoryPrincipalStore`. The in-memory merge does not touch secrets, and `DeleteForPrincipalAsync` returns immediately when storage is unavailable. A durable row exists only with `EfProtectedSecretStore`, registered together with `EfPrincipalStore`.

Task 399's Results keep the method as the user-deletion path. No delete-user endpoint or other product caller exists in the tree. The method still has no product caller.

Impact. Purpose line 2 says this type removes the target when the principal is retired. The merge save removes the row. This type is not on that path. On a storage failure the method logs `LogStorageFailed` and returns a completed task, so a caller would see success while the row remained. No product caller reaches that return.

Checked and left standing. Profile clear is `ClearAsync`: it refuses when the mode is Off and returns 503 on storage failure. The test and the fake are the only callers. Both go away with the interface member.

Remedy. Delete the interface member, the implementation, `Delete_Removes_Only_That_Users_Row`, the fake member, the retirement clause in the Purpose, and the Design sentence "Delete removes the row and does not unprotect." The merge save stays the retirement delete.

ORACLE_RESULT: Done

Status: complete
