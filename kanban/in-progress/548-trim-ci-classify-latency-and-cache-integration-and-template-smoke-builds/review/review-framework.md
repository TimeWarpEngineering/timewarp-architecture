# Review framework — task 548

**Date:** 2026-12-06
**Host task:** kanban/in-progress/548-trim-ci-classify-latency-and-cache-integration-and-template-smoke-builds/
**Diff scope:** Round 1 reviewed branch `task/548-trim-ci-classify-latency-and-cache-integration-and` vs `master` (merge-base `550c8c8bc`), 16 files, +348/−88. Product paths: `.github/actions/setup-ci/action.yml`, `.github/workflows/workflow.yml`, `.github/app-workflows/workflow.yml`, `tools/dev-cli/` (build, workflow, test groups, skill-spec lint, app CI shape), the dev-cli tests that pin those, `skills/tw-dev-cli/`, and `skills/tw-deploy/references/release-deploy.md`. Round 2 reviews the fix delta since that round: commit `30f9e8bf3` (the cache-key path) and kitchen land `eb5c0147c`.
**Plan / brief:** Trim `classify`, `ci (integration)`, and `template-smoke` by caching one dev CLI build and skipping the repeated full build on the integration and publish legs, without dropping tests, smoke checks, or the `Directory.Packages.props` triggers. Round 2 checks that the port file is on that cache key.
**Effort:** round 2 is 1 (general only); round 1 was 2 (general only)
**Reviewer roster:** general
**Session IDs:** implementer-claude session `5ecdfa64-9a58-42fa-92fb-8210f470f605` (recorded on `task.md`). Round 1 review oracle: grok; no vendor session id was exposed. Fix pass: implementer-claude session `5700a355-9f22-447f-89d9-15bb03b3c744`. Round 2 review oracle: grok, this walk; no vendor session id was exposed.

## Budget (by-diff)

Round 1 (full branch): 436 lines, effort 2, turn cap 120, roster general.
Round 2 (fix delta): the numbers below.

- Lines changed: 90
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
