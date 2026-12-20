# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: f8a17f34d3eeabab25801706e2d7dc7cee72efc0..fdbe92331f8e96e3961f7adf53b44487bd3fe7d6
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: readme.md:62

readme.md is packed as the template's NuGet package readme (the timewarp-architecture-template.csproj `None Include="..\..\..\readme.md"`). Its "What a generated app contains" section still says `tools/dev-cli/` ships with `.timewarp/dev.jsonc` (its settings). After this change a generated app gets only `.tools/timewarp/dev-cli/dev.jsonc`, and template-smoke now fails if a legacy copy is present. So the package page tells consumers the wrong path. Fix: change that bullet to `.tools/timewarp/dev-cli/dev.jsonc`. Optionally add that existing apps on `.timewarp/dev.jsonc` keep working through DevCli's legacy fallback.

## Reviewer notes

Reviewed the full master...HEAD diff against task.md and the implementer's restatement, which matches the task, so there is no misread. Findings by area:
- Pins: TimeWarp.Nuru and TimeWarp.Nuru.DevCli move together to 4.0.0-beta.26, which meets 'beta.26 or later'.
- Packing: the csproj maps the root legacy file to `.tools/timewarp/dev-cli/dev.jsonc` in the package. Architecture's own `.timewarp/dev.jsonc` stays, as the task requires for this stage.
- Config discovery: WorkflowTemplateRepository replaces the BuildConfigFile constant with DevCliConfigLocator.LocateInRoot in both readers. I read the locator in the 4.0.0-beta.26 package. A missing file still returns the same defaults (null attestation mode; read with a null config). Read and parse errors keep the same catch filters and outcomes. The messages now name the path that was selected. The readers ignore the locator's warning when two copies differ, but no repository is set up that way: Architecture has only the legacy file and generated apps have only the vendor file.
- Classification: TemplateRootFiles lists both paths, and the IsTemplatePath and ClassifyCiLegs tests cover both.
- Template smoke: the manifest requires the vendor path, ScannedRoots now includes `.tools`, and a legacy copy fails the run.
- Generated app workflow: the push filter adds `.tools/**` and keeps `.timewarp/**`. The pull_request trigger has no paths filter, so a config edit in a pull request always runs classify.
- Comments: the edited comments stay inside Purpose and Design regions.
- Shipped sources: a search of tools/ and skills/ finds no other hard-coded `.timewarp/dev.jsonc`.
- Recorded results: they cover build, the targeted tests, check-version, a classifier fixture, the package and generated-tree contents, template-smoke and audit.
Conclusion: one open suggestion, M1. The packed readme.md still documents the legacy config path for generated apps.
