# Turn the comment rule on for tools, then repo-wide

## Goal (implementer restatement)

C# comments belong only in a file's Purpose, Design, or Open Questions region. This task clears
`tools/` and the yarp program the root setting newly covers, then turns TWA0053 and TWA0054 on as
warnings for every `*.cs` file and removes the per-area sections from 562-003, 562-004, and
562-005. Purpose keeps what the file is for. A reason or a constraint moves into Design and names
the member. A TODO would move to Open Questions. History, a restatement, commented-out code, and
`///` are removed. Tooling markers stay. Package content stays undiagnosed, so the DevCli content
files the dev CLI compiles in are not flagged. `AGENTS.md` names both ids in one Hard rules line.
Done is a clean `dev build` and a passing `dev template-smoke --matrix`.

Review round 1 left nine Design gaps. The DottedSmokeName sentence is false: that name is dotted,
and the generate-only check asserts `appNameKebab` yields `DottedSmokeKebabName`. The runner must
say matrix names have no separators, which is why the loop asserts `name.ToLowerInvariant`.
`PublishEnvironment` and `PublishFilesAsync` must say the publish environment carries only the
passkey host and no secrets. The other lines restore a lost reason: `ConfigureMiddleware` before
`MapDefaultEndpoints`, `PurgeStaleSmokeCacheEntries`, the ordinal match in `ValidateLaunchProfile`,
any HTTP status in `RegistryAnswersAsync`, missing-kind precedence in `CollectClusterProblems`, the
tier-1 presence check on `FamilyTestArtifacts`, and why `SmokeAttemptTimeout` is 90 seconds.

## Description

### Summary

Make `tools/` clean, then turn TWA0053 and TWA0054 on at the root and delete the per-area
sections.

### Why

> Decision, Steven 2026-12-02: in C#, a comment is allowed only inside a file's Purpose,
> Design or Open Questions region. The rule is absolute. `///` XML doc comments are not an
> exception, in packed libraries or anywhere else. Text that a tool consumes (OpenAPI, CLI
> help, MCP tool lists) lives in an attribute, so there is one source of truth. Steven:
> "We don't want two sources of truth, we only want one." "yes make it absolute".
> The reader we optimize for is an agent that has the source. Purpose and Design say what a
> file is for and why it is the way it is. A comment beside a line is checked by nothing and
> can only match the code or be wrong.
See the parent 562.

### What

- Strip `tools/` following the parent's handling list: about 1,080 `///` lines and 180 `//`
  lines outside regions in 161 files.
- Set both rules to warning at the root of `.editorconfig` and remove the per-area sections
  562-003, 562-004 and 562-005 added.
- Fix whatever the root setting newly reports (for example `timewarp-templates/` and any
  `.cs` outside the areas above).
- `tools/` has its own analyzer wiring (`tools/Directory.Build.props` silences diagnostics for
  package content files). Confirm the rules run on `tools/` source and not on package content.
- State the rule in `AGENTS.md` Hard rules in one line, naming TWA0053 and TWA0054.
- After editing `tools/dev-cli`, gate with a fresh dev binary (self-install or the runfile),
  not a stale `./bin/dev`.

## Checklist

- [x] Both rules are warnings at the root, with no per-area sections left
- [x] The whole repo builds with 0 warnings
- [x] `AGENTS.md` names the rule
- [x] `dev build`; `dev template-smoke --matrix` passes

## Depends on

- 562-004
- 562-005

## Results

TWA0053 and TWA0054 are warnings on the root `[*.cs]` section, and the per-area sections from 562-003, 562-004, and 562-005 are gone. Comments outside Purpose, Design, and Open Questions are removed from `tools/` and from `source/container-apps/yarp`, including `///`. A reason or a constraint that the code does not show is in that file's Design region and names the member. Review round 1 had dropped nine of those reasons, and one added sentence said DottedSmokeName has no separator. That sentence now says the generate-only check asserts `appNameKebab` yields `DottedSmokeKebabName`, the runner says matrix names have no separators, and `PublishEnvironment` and `PublishFilesAsync` say the publish environment carries only the passkey host and no secrets. The other restored lines name `ConfigureMiddleware`, `PurgeStaleSmokeCacheEntries`, `ValidateLaunchProfile`, `RegistryAnswersAsync`, `CollectClusterProblems`, `FamilyTestArtifacts`, and `SmokeAttemptTimeout`. History, restatements, and the usage banners are gone. Tooling prefixes stay. The analyzer skips NuGet package content, so the DevCli content files the dev CLI compiles in are not diagnosed. `AGENTS.md` names both rules.

### How to validate

Smoke: `./bin/dev build`.
Expect: the build finishes with no warnings. The diff is Design comments, so the installed `./bin/dev` is unchanged and self-install is not repeated.

Smoke: `./bin/dev template-smoke --matrix`.
Expect: `Template smoke SUCCEEDED`. Not re-run on this fix pass; the prior pass recorded that result and this pass changes no smoke behavior.

Smoke: `./bin/dev test --no-build` on the dev-cli test files that name the edited types.
Expect: each file passes. None of these files is a standalone runfile (no `#if !JARIBU_MULTI`); CI runs the project. `TemplateSmokeMatrix`, `TemplateSmokeRunner`, `TemplateSmokePackaging`, `TemplateSmokeTestTables`, `DeployRunner`, `AspirePublish`, `AspireDeployPreflight`, and the yarp `Program` have no test file that names the type. The build is their gate.

Gates:

- `./bin/dev build` — completed successfully (133.5s); the log shows no warnings
- `./bin/dev test --no-build` on the seven files below, one invocation — 20 class runs, all passed. None is a standalone runfile (no `#if !JARIBU_MULTI`); CI runs the project
- `tests/tools/dev-cli-tests/aspire-run-tests.cs` — 31 passed
- `tests/tools/dev-cli-tests/db-nuke-tests.cs` — 7 passed
- `tests/tools/dev-cli-tests/aspire-deploy-arguments-given-tests.cs` — 12 passed
- `tests/tools/dev-cli-tests/aspire-deploy-cluster-checks-given-tests.cs` — 16 passed
- `tests/tools/dev-cli-tests/aspire-deploy-parameters-given-tests.cs` — 15 passed
- `tests/tools/dev-cli-tests/aspire-deploy-preflight-given-tests.cs` — 16 passed
- `tests/tools/dev-cli-tests/deploy-pipeline-tests.cs` — 17 passed
- `ganda repo audit` — 43 passed, 0 failed, 1 warning (vscode-window-icon)

### Review

- Round 1 (effort 3, roster general): 2 bug, 6 suggestion, 1 nit. The fix pass restored each lost Design reason and corrected the DottedSmokeName sentence.
- Round 2 (effort 2, roster general, fix delta `6467bcb04`): all nine findings fixed, no new findings.
- Final counts: bug 2 fixed, suggestion 6 fixed, nit 1 fixed; 0 open, 0 wontfix.
- Disposition: **clean**.
- Files: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-02)
- Implementation: implementer walk (2026-12-04)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 20f9d9d5-ae7a-4ff5-9eab-bad3ac8a6c86, max-turns 500, Done — 2026-12-04T05:55:21Z
- Review oracle round 1: Claude Code (claude-opus-5-5), effort 3, roster general, max-turns 200 — 2026-12-04; 9 open findings (M1–M9), fix pass requested
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 6a8d74b5-fca6-4b08-9f46-7d108a9d6979, max-turns 200, artifacts general.md, merged.md — 2026-12-04T06:01:15Z
- Fix pass (implement-fix-2): restored the nine Design reasons from review round 1, including the publish-environment secret constraint and the corrected DottedSmokeName sentence (2026-12-04)
- Review oracle round 2: Claude Code (claude-opus-5-5), effort 2, roster general, max-turns 120 — 2026-12-04; 0 open, disposition clean

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7, M8, M9
- Round 2: Done
