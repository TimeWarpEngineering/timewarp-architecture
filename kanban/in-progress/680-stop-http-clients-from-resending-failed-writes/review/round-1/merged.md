# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: c85954e63b642e9fdeb6a69c1331a782279d2da9..a3d6b5c2a91e048458edc86335b00caabfb19db9
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/container-apps/aspire/aspire-tests/global-usings.cs:7

Violation. The change edits an `#if(web)` region that ships in generated apps, but the recorded validation covers only the default variant. Trigger (produced): generating an app with `--web false`. The aspire-tests project and the new service-defaults-http-resilience-tests.cs ship in that app, and the new test needs the two usings this change moved out of the region (Microsoft.Extensions.DependencyInjection and System.Net). AGENTS.md ("Before a PR") says to add `--matrix` for `#if flag` changes, because PR CI smokes only the default app. Work.md Results record `./bin/dev template-smoke` for the default app only. Impact: a web-off compile or unused-using error would not show until the nightly matrix run, after merge. Reading the code, I expect the web-off build to pass, so this is a gap in the record and not a known break. Fix: run `./bin/dev template-smoke --variant SmokeNoWeb` (or `--matrix`) and record the result under `### How to validate` in work.md. Fix the usings if it fails. Recurrence: the nightly matrix already covers this; no new check is needed.

## Reviewer summary

The retry fix is correct and matches the task. One finding is open, and it is about a missing validation record, not a product defect.

The shared handler in AddServiceDefaults now calls Retry.DisableForUnsafeHttpMethods(). The EXTEXP0001 suppression covers only that call and is listed in the shipped inventory and the audit baseline. The chat and Entra clients still remove the handler. The Design region says why writes are not retried. The new test sends through a real factory client: a POST answered with 500 is sent once, and a GET answered with 500 is sent twice. The implementer's restatement matches the task, so there is no misread to record.

M1: the change moves two global usings out of an `#if(web)` region in the shipped aspire-tests project. Results record only the default template smoke. AGENTS.md asks for the matrix when an `#if flag` region changes, and pull request CI does not build the web-off app. The fix pass should run `./bin/dev template-smoke --variant SmokeNoWeb` and record the result. From reading the code I expect it to pass.

I ran no build, test, audit or targeted command; I relied on the recorded results and read-only inspection. I added the round 1 status to work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1
