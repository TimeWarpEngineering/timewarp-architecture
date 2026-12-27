# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: c85954e63b642e9fdeb6a69c1331a782279d2da9..a3d6b5c2a91e048458edc86335b00caabfb19db9
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/container-apps/aspire/aspire-tests/global-usings.cs:7

Violation. The change edits an `#if(web)` region that ships in generated apps, but the recorded validation covers only the default variant. Trigger (produced): generating an app with `--web false`. The aspire-tests project and the new service-defaults-http-resilience-tests.cs ship in that app, and the new test needs the two usings this change moved out of the region (Microsoft.Extensions.DependencyInjection and System.Net). AGENTS.md ("Before a PR") says to add `--matrix` for `#if flag` changes, because PR CI smokes only the default app. Work.md Results record `./bin/dev template-smoke` for the default app only. Impact: a web-off compile or unused-using error would not show until the nightly matrix run, after merge. Reading the code, I expect the web-off build to pass, so this is a gap in the record and not a known break. Fix: run `./bin/dev template-smoke --variant SmokeNoWeb` (or `--matrix`) and record the result under `### How to validate` in work.md. Fix the usings if it fails. Recurrence: the nightly matrix already covers this; no new check is needed.

## Reviewer notes

Reviewed the full product diff, the task spec, the implementer's restatement and Results, the original RR-hosts-01 finding, the web server's named clients, the chat and Entra handler removals, template.json exclusions, and the template-smoke variants.

Correctness: the option is set inside ConfigureHttpClientDefaults, so every factory client in a host that calls AddServiceDefaults gets it, including the web server's self-call client. The filter turns off retries for POST, PUT, PATCH, DELETE and CONNECT, and GET keeps the standard retries. The attempt timeout is unchanged, so the chat and Entra removals are still needed, and they are untouched.

Suppression: the pragma wraps only the experimental call. It has one inventory line with a removal condition and one baseline entry. The task asked for this suppression, so it does not silence a check improperly.

Test: it builds a client through AddServiceDefaults with a counting primary handler, and asserts both the send count and the final status. The POST case would fail on the old code, because the second send returns 200. PUT, PATCH and DELETE are not tested separately; they go through the same library call and the task did not ask for them.

Plan alignment: the restatement matches the task, with no misread.

Record: build, the new tests, the exception check, the version check, default template smoke and audit are recorded as passing. The web-off template variant is not, although an `#if(web)` region changed (M1).

Conclusion: the product change is sound. One validation record is missing.
