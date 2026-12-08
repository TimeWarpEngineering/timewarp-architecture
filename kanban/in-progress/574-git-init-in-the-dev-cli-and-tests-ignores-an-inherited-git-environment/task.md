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

## Goal (implementer restatement)

Stop `git init` from rewriting a shared bare repo's `core.bare`. Every place in the dev CLI and the
tools tests that makes a new repo goes through one helper. The helper runs git with `GIT_DIR`,
`GIT_WORK_TREE`, `GIT_INDEX_FILE`, `GIT_COMMON_DIR` and `GIT_PREFIX` removed, for init and for the
add, commit and rev-parse that follow. Before init it refuses a target that is already a work tree
root, a bare repo or git dir, or a tracked part of another work tree, and names what it found.
After init it checks the git dir is `<target>/.git` and names the path otherwise.

Acceptance:

- One helper type; the four call sites (template-smoke dev CLI, template-publish-smoke
  `GitInitAsync`, client-name-scan `TempGit`, the architecture-start sandbox) use it.
- Tests on a throwaway bare repo in the temp directory: `GIT_DIR` and `GIT_WORK_TREE` exported in
  the parent leave `core.bare` true and make the new repo in the target; a worktree root target is
  refused by name and leaves `core.bare` true. Neither touches this repo's git dir.
- A test fails when a `"init"` string literal appears in a C# file outside the helper.
- `dev build` green; the touched test files pass.

## Checklist

- [x] Helper for the dev CLI; helper for the tests (one helper serves both: the sandbox runfile `#:include`s it)
- [x] Four call sites moved onto it
- [x] Environment cleared; refusal inside an existing work tree; git-dir check after init
- [x] Tests for both bad cases on a throwaway bare repo
- [x] Check against a raw `git init` outside the helper
- [x] `dev build`, `dev template-smoke` (`ganda repo audit` is the walk's host audit step)

## Results

`git init` in the dev CLI and the tools tests now goes through one helper,
`GitNewRepo` (`tools/dev-cli/services/git-new-repo.cs`). It runs git with `GIT_DIR`,
`GIT_WORK_TREE`, `GIT_INDEX_FILE`, `GIT_COMMON_DIR` and `GIT_PREFIX` removed, for init and for the
add, commit and rev-parse that follow. Before init it refuses a target that is a bare repo or git
dir, a work tree root, or a directory inside a work tree that the outer repo does not ignore, and
the message names what it found. After init, `rev-parse --git-dir` must print `.git`, otherwise the
failure names the git dir git found. The four callers use it: template-smoke's generated CLI
step, template-publish-smoke's `GitInitAsync`, client-name-scan's `TempGit`, and the
architecture-start sandbox (whose own git-dir check moved into the helper). The sandbox runfile
`#:include`s the same file, so there is one helper instead of two. New tests in
`tests/tools/dev-cli-tests/git-new-repo-tests.cs` build a throwaway bare repo with a worktree in the
temp directory and prove: exported `GIT_DIR` and `GIT_WORK_TREE` (the case that wrote
`core.bare = false` when reproduced with plain git) leave `core.bare` true and make the repo in the
target; a worktree root and a bare repo are refused by name with `core.bare` still true; an
unignored directory inside a worktree is refused; an ignored one (the `artifacts/` layout) gets a
nested repo. The single-owner rule is a test in the fast lane (`RawInitLiteral_Should_AppearOnlyInGitNewRepo`):
a `"init"` string literal in any tracked `.cs` file other than the helper fails it.

Deviation from the card: the refusal allows a directory inside a work tree when the outer repo
ignores it. template-smoke, template-publish-smoke and the sandbox generate apps under the ignored
`artifacts/` folder, and a nested repo there cannot change the outer repo. The alternative, moving
those apps to the temp directory, changes paths the sandbox and the smoke feed rely on. The helper
Design region records this. The helper is excluded from generated apps in `template.json`, because
all of its callers are template-only. Separately, the sandbox runfile did not compile before this
change (TWA0023 on ten pre-existing local names); those locals were renamed so the edited runfile
compiles.

Gates:

- `./bin/dev build` — PASS, 0 errors, 0 warnings.
- `./bin/dev test tests/tools/dev-cli-tests/git-new-repo-tests.cs tests/tools/dev-cli-tests/client-name-scan-tests.cs tests/tools/dev-cli-tests/template-smoke-dev-cli-tests.cs` — PASS:
  - `tests/tools/dev-cli-tests/git-new-repo-tests.cs` — passed (6 tests)
  - `tests/tools/dev-cli-tests/client-name-scan-tests.cs` — passed
  - `tests/tools/dev-cli-tests/template-smoke-dev-cli-tests.cs` — passed (covers the edited `TemplateSmokeDevCli`)
- `tests/tools/architecture-start-sandbox/architecture-start-sandbox-tests.cs` — not run (a 2-hour
  sandbox that runs template-smoke itself); compiled with `dotnet build` on the runfile: 0 errors,
  0 warnings.
- `./bin/dev template-smoke` — Template smoke SUCCEEDED; `artifacts/template-smoke/work/SmokeDefault/.git`
  was made by `GitNewRepo`; the shared bare repo's `core.bare` was still `true` afterwards.
- Mutation checks (reverted): with the environment clearing removed, `ExportedGitDirAndWorkTree_Should_InitTheTargetAndKeepCoreBare`
  failed; with a `"init"` literal added to a tracked test file, `RawInitLiteral_Should_AppearOnlyInGitNewRepo` failed and named it.
- No package reference changed, so `./bin/dev deps check` does not apply.

### How to validate

Smoke: `./bin/dev test tests/tools/dev-cli-tests/git-new-repo-tests.cs`
Expect: `GitNewRepo_.InitAsync_Given_` passed; the six tests create and delete their own temp repos.

Smoke: `./bin/dev template-smoke`
Expect: "Template smoke SUCCEEDED", `artifacts/template-smoke/work/SmokeDefault/.git` is a directory,
and `git config --file <bare repo>/config core.bare` still prints `true`.

Smoke: add `"init"` to any tracked `.cs` file other than `tools/dev-cli/services/git-new-repo.cs` and rerun the first test.
Expect: `RawInitLiteral_Should_AppearOnlyInGitNewRepo` fails and lists that file.

### Review

Round 1, effort 2, roster general. Counts: bug 0, suggestion 0, nit 0 (all open/fixed/wontfix zero). Disposition: clean. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`. The refusal-rule mismatch in `## Learnings` is the disclosed ignored-directory exception; it did not open a finding.

## Review

- Round 1: Done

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
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 56d80e3f-0f2e-4bbf-b11a-29788c4e4529, max-turns 500, Done — 2026-12-08T16:31:51Z
- Review oracle: Grok 4.7 (xAI), session 01a2567f-5153-7643-ab4f-6b6014871ab0, effort 2, roster general, round 1, clean — 2026-12-08
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2567f-5153-7643-ab4f-6b6014871ab0, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-08T16:37:30Z

## Learnings

- Misread: the Goal says init refuses a work-tree root, a bare repo or git dir, or a tracked part of another work tree. The task says the helper refuses when the target is already inside a git work tree, and a new nested repo is only made where no repo sits above it, or under the system temp directory. The implementation follows the Goal. An ignored directory inside a work tree (the `artifacts/` layout used by template-smoke, template-publish-smoke, and the sandbox) gets a nested repo. Results and the helper Design state that deviation and why. The incident cases stay covered: exported `GIT_DIR` and `GIT_WORK_TREE`, and a work-tree root, keep `core.bare` true. No product change from review.
