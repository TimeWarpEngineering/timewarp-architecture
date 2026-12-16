# Review framework — task 618

**Date:** 2026-12-16
**Host task:** kanban/in-progress/618-template-package-version-comes-from-source-directory-build-props-and-pr-ci-checks-the-package-set/
**Diff scope:** branch `task/618-template-package-version-comes-from-source` vs `master` (merge-base). Product diff: `.github/workflows/workflow.yml`, `source/Directory.Build.props`, `timewarp-templates/Directory.Build.props`, `tools/dev-cli/endpoints/workflow-command.cs`, `workflow-template-packages.cs`, `workflow-template-repository.cs`, `tools/dev-cli/services/release-packages.cs`, `workflow-path-classes.cs`, `tests/tools/dev-cli-tests/release-packages-tests.cs`, `workflow-path-classes-tests.cs`, `documentation/developer/guides/releasing.md`. 472 lines changed. Kitchen `task.md` and `work.md` are on the branch and are not product.
**Plan / brief:** `task.md`. One `<Version>` in `source/Directory.Build.props` for all 12 packages, both trees at 2.0.0-beta.39 with no further bump, local pack verifies the set, PR CI runs that check for version, packable-project, template, and package-rule changes, and the recorded reason PR `ci (publish)` missed the beta.38/beta.39 split.
**Effort:** 2
**Reviewer roster:** general
**Session IDs:** Grok `01a27db8-4e25-7c33-8700-73c462269171` (review). Implementer session `4534dc08-38d3-40ff-96cb-d4b464b1d0a5`.

## Budget (by-diff)

- Lines changed: 472
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/` and the kitchen `work.md` sections this review owns
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
