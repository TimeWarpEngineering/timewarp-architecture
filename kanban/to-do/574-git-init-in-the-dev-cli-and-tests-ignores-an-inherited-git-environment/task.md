# git init in the dev CLI and tests ignores an inherited git environment

## Description

On 2026-12-02 the shared bare repo for this project had `core.bare` set to `false`. Every
`ganda kanban` command then refused with "git status failed in origin-home … this operation must
be run in a work tree", in two sessions, until the flag was set back by hand.

The cause is `git init`. Run at the root of a worktree of a bare repo, or anywhere with `GIT_DIR`
and `GIT_WORK_TREE` inherited from a parent git process, it re-initialises the existing repo and
rewrites the shared config to `core.bare = false`. Reproduced on a throwaway bare repo with git
2.53.0:

| Where `git init` ran | `core.bare` after |
|---|---|
| New directory, `GIT_DIR` set to the worktree's git dir | true |
| New directory, `GIT_DIR` set to the bare repo | true |
| Root of a worktree, no environment | false |
| New directory, `GIT_DIR` and `GIT_WORK_TREE` both set | false |

Task 559 hit the same inheritance from the other side: its sandbox test's first commit landed in
the claim worktree, and the test now pins `GIT_DIR` to the generated app. That fixed one caller.
The others still run `git init` with whatever environment they were started in.

## Requirements

- One helper owns "make a new git repo in this directory" for the dev CLI, and one for the tests
  that cannot reference it. Every caller goes through it:
  - `tools/dev-cli/services/template-smoke/template-smoke-dev-cli.cs` (`git init --quiet` in the
    generated app)
  - `tools/dev-cli/endpoints/template-publish-smoke-command.cs` (`GitInitAsync`)
  - `tests/tools/dev-cli-tests/client-name-scan-tests.cs` (`TempGit.InitAsync`)
  - `tests/tools/architecture-start-sandbox/architecture-start-sandbox-support-tests.cs`
- The helper starts git with `GIT_DIR`, `GIT_WORK_TREE`, `GIT_INDEX_FILE`, `GIT_COMMON_DIR` and
  `GIT_PREFIX` removed from the child environment. The same applies to the git commands that
  follow in that directory (add, commit, rev-parse).
- Before `git init`, the helper refuses when the target directory is already inside a git work
  tree, and names that directory. A new nested repo is only ever made in a directory that has no
  repo above it, or one the caller created for the purpose under the system temp directory.
- After `git init`, the helper checks that the repo's git dir is `<target>/.git` and fails with
  the path it found otherwise. The sandbox test's existing check moves into the helper.
- A test proves the two bad cases: with `GIT_DIR` and `GIT_WORK_TREE` exported in the parent,
  and with the target set to a worktree root. Both use a throwaway bare repo made in the test.
  Neither may touch this repo's own git dir.
- When two things must agree, a build check holds them together: a raw `"init"` argument to a
  git process outside the helper fails the build or the test lane. Say which in the Design region.

## Checklist

- [ ] Helper for the dev CLI; helper for the tests
- [ ] Four call sites moved onto it
- [ ] Environment cleared; refusal inside an existing work tree; git-dir check after init
- [ ] Tests for both bad cases on a throwaway bare repo
- [ ] Check against a raw `git init` outside the helper
- [ ] `dev build`, `dev template-smoke`, `ganda repo audit`

## Notes

- Which caller flipped the flag on 2026-12-02 is not proven. It happened between 13:53 and 14:57
  UTC, while the walks for 559 and 560 were running. 559 was changing the sandbox test and
  recorded the inherited git dir; 560 ran `dev template-smoke`.
- Whether a git environment was inherited at all is not known. 559's note may only mean that git
  walked up from the app directory to the claim worktree. A git hook does export `GIT_DIR` to
  everything it starts, so the helper clears it either way.
- This is this repo's fault to fix. Only timewarp-architecture sessions saw it, and all 93 bare
  repos under the managed root were `true` on 2026-12-07. A ganda task was filed and deleted the
  same day (Steven, 2026-12-07). The symptom to recognise is ganda's refusal "git status failed in
  origin-home … this operation must be run in a work tree"; the fix is
  `git -C <bare repo> config core.bare true`. A second repo showing it is the evidence a ganda
  task would need.
- The dev CLI ships in generated apps, so the same fault is possible in any app that keeps its
  repo as a bare clone with worktrees.

## Session

- Created: e88c2717-b6a6-4937-98b3-0bb332150619 (2026-12-07)
- Ganda task reference removed; symptom and fix recorded here: e88c2717-b6a6-4937-98b3-0bb332150619 (2026-12-07)
