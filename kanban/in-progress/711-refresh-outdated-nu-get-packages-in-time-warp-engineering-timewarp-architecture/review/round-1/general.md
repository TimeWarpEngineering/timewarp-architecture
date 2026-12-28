# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7c7fab29c215e0ea8656713525757188e01024ad..68fb768c597dae9208b60c4df16f13d88cf6b23b
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tools/dev-cli/endpoints/workflow-template-release.cs:88

Opportunity. The release abort line no longer names why the version check failed. Trigger (produced): a release run where nuget.org is down, or the job token cannot read GitHub Packages. Before this change CheckVersionAbort.FormatAbortReason gave a specific reason, such as "nuget.org lookup failed — retry when nuget.org is reachable" or "add 'packages: read' to the job permissions". Now every case prints "check-version rejected {version}. See the package report above." Impact: a lookup failure reads as a rejected version. DevCli beta.30's Design region says the specific reason was added because a generic abort line sent operators to bump a version that was never published. The detailed error is still printed higher in the log, so this is lost clarity, not a wrong outcome. Fix: do what DevCli beta.33's own ReleasePipeline does. Call CheckVersionService.CheckAsync with the repo's checkVersionConfig packages and feeds, write the result with CheckVersionReport.Write, and abort with CheckVersionResult.AbortReason unless the outcome is NewVersion or PartiallyPublished. Also update step 2 of this file's Design region: it names CheckVersionCommand and says only fully published versions are refused, but beta.33 also refuses a version behind the latest. Recurrence: using the typed CheckVersionResult instead of Environment.ExitCode keeps the cause attached to the outcome.

### M2 — Severity: suggestion — Status: open

- Location: skills/tw-csharp/SKILL.md:149

Opportunity (documentation drift caused by this bump). The skill tells readers to configure TW0001 with `excluded_files`, but TimeWarp.SourceGenerators 1.0.0-beta.24 removed that option from TW0001 and TW0007 and silently ignores existing entries. Evidence: the upstream release notes for task 076, and a string search of the analyzer DLLs that finds `excluded_files` 3 times in beta.23 and 0 times in beta.24. Trigger (produced): an agent in this repo, or in an app generated from the template, follows the skill to exempt a file. Impact: the entry does nothing and TW0001 still fails the build. This repo is the source of the skill, so the stale text also reaches other machines through skill sync. Fix: remove `excluded_files` from the example and say an exemption is an .editorconfig section matching the file with `dotnet_diagnostic.TW0001.severity = none`, which counts toward the suppression baseline. Run `dev lint-skills` afterwards, as AGENTS.md requires for changes under skills/. Recurrence: no existing check compares option names in skills with the analyzer package.

### M3 — Severity: suggestion — Status: open


Opportunity. The recorded results do not cover the code with the most behavior in this change. The diff edits the domain class-model generator (domain-class-reader.cs, domain-class-reader-storage.cs, domain-model-reader.cs), but work.md records no run of its suite, tests/analyzers/timewarp-architecture-sourcegenerator-tests, which holds the multiplicity, association and golden cases. It also records no regenerate-generated check of goldens/domain-model. The architecture-conformance-tests and dev-cli-tests suites were edited too, and are recorded only as "CI runs the owning suite". Trigger (produced): a reader using `### How to validate` to confirm the Ramani adaptation. Impact: the build and template-smoke exercise only the shipped model (Roles), so an error in the other multiplicity or refusal paths would first show up in CI. I found no such error by reading the code. Fix: run `./bin/dev test --project` for timewarp-architecture-sourcegenerator-tests, architecture-conformance-tests and dev-cli-tests, run `dev regenerate-generated` and confirm it leaves no diff, then record the commands and results in work.md. Recurrence: none needed beyond the recorded result; CI remains the final gate.

## Reviewer notes

Reviewed the full diff from the merge base with origin/master to 68fb768c, plus the task, the restatement and the recorded results.

Spec: all 17 pins moved and the version is 2.0.0-beta.48. The six pins beyond the listed targets are recorded under Spec corrections with the audit as the reason. The restatement matches the task, so there is no misread.

Domain generator: the typed condition and association kinds replace the old string comparisons one for one. Multiplicity still goes through its original text, so accepted spellings and messages do not change. DomainModelReader.IsMany now overlaps with ClassModelMultiplicity.IsCollection. I did not raise it, because the implementer recorded why the text is kept and switching would widen the accepted spellings.

Possible weakened checks: two edits look like it and neither is. The 57 removed Proves attributes follow Jaribu's upstream removal of prove mode (commit f69cc56), and no test body or assertion changed. The removed Diagnostics assertion is covered by PackageModelBuilder.Build, which now throws on any validator diagnostic, and the explicit DefinitionValidator assertion remains.

TW0007: the excluded_files entries were dead in SourceGenerators beta.24, so deleting them is right. The shared test helpers now use aliases and static imports, which the rule skips by design, and no suppression was added.

Dev CLI: CiRunLookup keeps the same workflow, commit and success filters and the same candidate order, and a non-zero gh exit still takes the failure path. DevCliConfigLocator now reads only .tools/timewarp/dev-cli/dev.jsonc, which is the file this repo has. The attestation calls pass the right pull-request flag. The release version check lost its specific abort reason (M1).

Documentation: one shipped skill still names the removed option (M2).

Recorded gates: the build, four runfiles, template-smoke and the audit are recorded as passing. The generator, conformance and dev CLI suites are not (M3).

Merge state: the branch is 37 commits behind origin/master. A trial merge has no conflicts, and a search of the merged tree found no new uses of Proves, WithFile or the old locator result.

Conclusion: the bump and its adaptations are sound. Three suggestions are open and none is a bug.
