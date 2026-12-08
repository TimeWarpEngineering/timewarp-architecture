# Round 1 — general
**Date:** 2026-12-08
**Scope reviewed:** branch `task/574-git-init-in-the-dev-cli-and-tests-ignores-an` vs `master`, product commit `1808f30aa`, checked against the original requirements and `## Goal (implementer restatement)`.

## Summary

`GitNewRepo` (`tools/dev-cli/services/git-new-repo.cs`) is the only place that passes `"init"` to git. `Git` drops `GIT_DIR`, `GIT_WORK_TREE`, `GIT_INDEX_FILE`, `GIT_COMMON_DIR`, and `GIT_PREFIX` on the child for init and for later add, commit, and rev-parse. `InitAsync` refuses a missing directory, a bare repo or git dir, a work-tree root, and an unignored directory inside a work tree, and each refusal names the target. After init, `rev-parse --git-dir` must print `.git`, and the failure names the git dir git found otherwise. The four callers use it: template-smoke's generated CLI, template-publish-smoke's commit, client-name-scan's `TempGit`, and the architecture-start sandbox (include of the same file, plus `GitNewRepo.Git` for add, commit, and rev-parse). The sandbox's old absolute git-dir check moved into the helper. `template.json` excludes the helper with the other template-only services. The dev-cli test project compile-includes it.

The recorded `## Results` cover the change: `./bin/dev build` pass, the new git-new-repo tests plus client-name-scan and template-smoke dev-cli tests, a compile of the sandbox runfile, `./bin/dev template-smoke` with `core.bare` still true, and two reverted mutation checks. The two-hour sandbox run is disclosed as not run. No package reference changed. This review did not re-run those gates.

One suspicion was checked and dropped. `RawInitLiteral_Should_AppearOnlyInGitNewRepo` lists tracked files with `git ls-files -- '*.cs'`. A pathspec `*.cs` can mean only the repo root. Command: `git ls-files -- '*.cs'` (read-only), reason: the guard would not see a nested `"init"` literal if the pathspec did not recurse. It listed 2153 files, including `tools/dev-cli/services/git-new-repo.cs`.

No product defect. The restatement's refusal rule is narrower than the task's "no repo above it, or under the system temp directory" sentence. Results and the helper Design state that ignored directories inside a work tree are allowed, and why. That is a disclosed contract change, not a silent weakening. See `## Learnings`.

## Issues

None.
