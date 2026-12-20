# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: f8a17f34d3eeabab25801706e2d7dc7cee72efc0..fdbe92331f8e96e3961f7adf53b44487bd3fe7d6
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: readme.md:62

readme.md is packed as the template's NuGet package readme (the timewarp-architecture-template.csproj `None Include="..\..\..\readme.md"`). Its "What a generated app contains" section still says `tools/dev-cli/` ships with `.timewarp/dev.jsonc` (its settings). After this change a generated app gets only `.tools/timewarp/dev-cli/dev.jsonc`, and template-smoke now fails if a legacy copy is present. So the package page tells consumers the wrong path. Fix: change that bullet to `.tools/timewarp/dev-cli/dev.jsonc`. Optionally add that existing apps on `.timewarp/dev.jsonc` keep working through DevCli's legacy fallback.

## Reviewer summary

I reviewed task 641 at fdbe92331 against master. The diff is 12 files, 116 lines. It used effort 1 and the general axis. No evidence files were listed for this round.

The change does what the task asks:
- The TimeWarp.Nuru and TimeWarp.Nuru.DevCli pins both move to 4.0.0-beta.26.
- The template csproj now packs the root `.timewarp/dev.jsonc` as `.tools/timewarp/dev-cli/dev.jsonc`. Architecture keeps its own legacy file.
- `WorkflowTemplateRepository` no longer has the hard-coded `BuildConfigFile`. It finds the config with `DevCliConfigLocator.LocateInRoot`. I read that locator in the 4.0.0-beta.26 package: it checks the vendor path, then the pilot path, then the legacy path. A missing file still gives the same defaults as before, and an unreadable file still prints the same errors, now naming the path that was actually read.
- `WorkflowPathClasses.TemplateRootFiles` classifies both config paths as template inputs. The tests cover both paths for template smoke and the CI legs.
- The template smoke manifest now requires the vendor path, scans `.tools`, and fails if a legacy `.timewarp/dev.jsonc` copy appears in the generated app.
- The generated app's push filter adds `.tools/**` and keeps `.timewarp/**`. A new shape test asserts both.

The implementer's restatement of the goal matches the task word for word, so no misread is recorded.

The recorded results cover the change: build with 0 warnings, the three targeted test files, `check-version`, a classifier fixture with only the vendor config, a check of the package contents (one `dev.jsonc`, at the vendor path), `template-smoke`, and `audit --fix`. I ran no gates and no targeted command.

One finding is open. M1 (suggestion): `readme.md:62` is packed as the NuGet package readme. Under "What a generated app contains" it still says the dev CLI ships with `.timewarp/dev.jsonc`. Generated apps now get only `.tools/timewarp/dev-cli/dev.jsonc`, so this text is wrong. `documentation/developer/guides/releasing.md:79` describes Architecture's own legacy config, which this stage keeps, so it is still correct.

I added a review-round line under `## Session` in `work.md` and left it unstaged. A fix pass is needed for M1.

## Reviewer detail

fix pass needed for open findings M1
