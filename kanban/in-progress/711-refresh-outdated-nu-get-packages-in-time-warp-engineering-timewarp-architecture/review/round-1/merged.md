# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7c7fab29c215e0ea8656713525757188e01024ad..68fb768c597dae9208b60c4df16f13d88cf6b23b
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: tools/dev-cli/endpoints/workflow-template-release.cs:88

Opportunity. The release abort line no longer names why the version check failed. Trigger (produced): a release run where nuget.org is down, or the job token cannot read GitHub Packages. Before this change CheckVersionAbort.FormatAbortReason gave a specific reason, such as "nuget.org lookup failed — retry when nuget.org is reachable" or "add 'packages: read' to the job permissions". Now every case prints "check-version rejected {version}. See the package report above." Impact: a lookup failure reads as a rejected version. DevCli beta.30's Design region says the specific reason was added because a generic abort line sent operators to bump a version that was never published. The detailed error is still printed higher in the log, so this is lost clarity, not a wrong outcome. Fix: do what DevCli beta.33's own ReleasePipeline does. Call CheckVersionService.CheckAsync with the repo's checkVersionConfig packages and feeds, write the result with CheckVersionReport.Write, and abort with CheckVersionResult.AbortReason unless the outcome is NewVersion or PartiallyPublished. Also update step 2 of this file's Design region: it names CheckVersionCommand and says only fully published versions are refused, but beta.33 also refuses a version behind the latest. Recurrence: using the typed CheckVersionResult instead of Environment.ExitCode keeps the cause attached to the outcome.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: skills/tw-csharp/SKILL.md:149

Opportunity (documentation drift caused by this bump). The skill tells readers to configure TW0001 with `excluded_files`, but TimeWarp.SourceGenerators 1.0.0-beta.24 removed that option from TW0001 and TW0007 and silently ignores existing entries. Evidence: the upstream release notes for task 076, and a string search of the analyzer DLLs that finds `excluded_files` 3 times in beta.23 and 0 times in beta.24. Trigger (produced): an agent in this repo, or in an app generated from the template, follows the skill to exempt a file. Impact: the entry does nothing and TW0001 still fails the build. This repo is the source of the skill, so the stale text also reaches other machines through skill sync. Fix: remove `excluded_files` from the example and say an exemption is an .editorconfig section matching the file with `dotnet_diagnostic.TW0001.severity = none`, which counts toward the suppression baseline. Run `dev lint-skills` afterwards, as AGENTS.md requires for changes under skills/. Recurrence: no existing check compares option names in skills with the analyzer package.

### M3 — Severity: suggestion — Status: open

- Axis: general

Opportunity. The recorded results do not cover the code with the most behavior in this change. The diff edits the domain class-model generator (domain-class-reader.cs, domain-class-reader-storage.cs, domain-model-reader.cs), but work.md records no run of its suite, tests/analyzers/timewarp-architecture-sourcegenerator-tests, which holds the multiplicity, association and golden cases. It also records no regenerate-generated check of goldens/domain-model. The architecture-conformance-tests and dev-cli-tests suites were edited too, and are recorded only as "CI runs the owning suite". Trigger (produced): a reader using `### How to validate` to confirm the Ramani adaptation. Impact: the build and template-smoke exercise only the shipped model (Roles), so an error in the other multiplicity or refusal paths would first show up in CI. I found no such error by reading the code. Fix: run `./bin/dev test --project` for timewarp-architecture-sourcegenerator-tests, architecture-conformance-tests and dev-cli-tests, run `dev regenerate-generated` and confirm it leaves no diff, then record the commands and results in work.md. Recurrence: none needed beyond the recorded result; CI remains the final gate.

## Reviewer summary

Round 1 reviewed commit 68fb768c against the task, the implementer's restatement and the sources of the new packages. No bugs found. Three suggestions are open, so the walk needs a fix pass.

What the change does:
- It bumps all 17 TimeWarp pins and sets the version to 2.0.0-beta.48.
- Six pins (the Nuru, Amuru and Jaribu pairs) go past the versions the task lists. The record says the package-pin-currency audit required it, and the change is noted under Spec corrections.
- The code adaptations match the new package APIs. The two edits that look like weakened checks are sound: Jaribu retired prove mode upstream, and Ramani's PackageModelBuilder.Build now throws on any definition error.

Open findings:
- M1: a failed version check in the release run no longer names its cause on the abort line. It says "rejected" even when a feed simply could not be read.
- M2: the shipped tw-csharp skill still tells readers to use `excluded_files` for TW0001. SourceGenerators beta.24 silently ignores that option.
- M3: the recorded results show no run of the test suites that cover the domain generator, the conformance model or the dev CLI, although the change edits all three.

I ran no build, tests or audit. Checks were read-only: comparing package sources, searching strings in the analyzer DLLs, and a trial merge. The branch is 37 commits behind origin/master. It merges without conflicts, and the merged tree has no new uses of the removed APIs I searched for.

The restatement matches the task, so no misread was recorded. I did not edit work.md, because there is no disposition yet.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
