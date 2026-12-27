# Prevent role permission edits from removing the last active human administrator

Lands-with: 698

## Description

Task 698 found that SetRolePermissions can leave nobody able to manage accounts. Grant Operator both admin.roles.manage and admin.principals.manage, move the sole administrator to Operator, then remove admin.principals.manage from Operator. ProtectedCoreConflict protects only Administrator.

## Depends on

- 698

## Checklist

- [x] Reproduce this sequence in a handler test and expect 409 with the previous grants intact.
- [x] Use AdminLockoutGuards to check the proposed grants against active humans and effective roles, including bootstrap administrators.
- [x] Serialize the check and role-permission write with role assignments and competing permission edits in memory and PostgreSQL.
- [x] Test concurrent assignment and grant removal on both stores and verify a safe edit still succeeds.

## Resume note

2026-12-27

```text
If the pull request has merge conflicts with master: other tasks of the same set merged first. Merge origin/master into this branch, resolve the conflicts so that both sides keep their intent, run the build and the tests, and commit. Do not rebase. If it stopped for another reason, read the reason in work.md and continue from there.
If the branch took TimeWarp.SourceGenerators 1.0.0-beta.24 (the audit moves outdated pins when a pin file changes) and the build now reports TW0007 or TW0001: that release deleted the `excluded_files` option. Replace each such `.editorconfig` section with one for the same files that sets the rule's `severity = none`. This is planned (timewarp-source-generators task 081); it is part of taking the pin, not a new exemption. Do not pin an older version.
If the branch took TimeWarp.Taratibu 1.0.0-beta.30 and the build reports a changed member, adapt the caller to the new API and keep the behavior.
If it parked at the evidence gate although a screenshot exists: the `covers` clause in `evidence/readme.md` counts only when every name in it is a file or route this change adds or modifies. Remove the names of deleted files from it. The page with route "/" is `evidence/page.png`.
If origin/master already took a package update that blocks this branch, merge master and take its pins and its edits. Do not solve the update a second time.
In a `covers` clause, write a file name that contains dots with its extension, for example `TimeWarp.State.Plus.lib.module.js`.

Card timewarp-nuru 725 only: decided on 2026-12-28 by the coordinating session that filed this card. TimeWarp.Nuru KEEPS its reference to Amuru, because capability search (`capability-search.cs`) uses it. The sentence "TimeWarp.Nuru then drops its reference to Amuru" in the card no longer applies. Do not replace the process execution of the search. The rest of the card is done: remove the Blocked section from work.md, record this decision there, and finish.
Card timewarp-nuru 726 only: the Amuru group stays, and its reason is capability search.
```
