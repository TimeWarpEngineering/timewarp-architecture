# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: fa30ce9367e5960141bf769fa251517df8fba5eb..1c112ef6292cc1516d6adf55721338377533c6ce
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 3 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/architecture/architecture-conformance-tests/architecture-package-model.cs:80

Violation. The new project was missing from the architecture package model, so the conformance test would fail. Fixed in 06e5acb8f: the model has the Mail package bound to timewarp-mail and the edges Mail -> Modules, WebApplication -> Mail and WebServer -> Mail, which match the project references in the csproj files. work.md records a passing ./bin/dev test --project architecture-conformance-tests run.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/analyzer-exception-inventory.directives.cs:306

Opportunity. IsExcludedTree did not exclude timewarp-mail although template.json does. Fixed in 06e5acb8f: the library is in both the prefix checks and the exact-path checks. The new test ExcludedLibraries_Should_StayOutsideTheInventory reads the unconditional source/libraries excludes from template.json and asserts that none is scanned, so a future library cannot be missed the same way.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: AGENTS.md:46

Opportunity (documentation drift). Package and pin counts were stale in several files. Fixed in 06e5acb8f: the literal counts were removed from AGENTS.md, releasing.md, workflow.yml, the template csproj and the dev-cli Design regions. A search finds no remaining stale count, and the counts still written in the props files and release-packages-tests (12 pins, 13 packages) are correct.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-mail/mail-options.cs:1

Opportunity. The regions did not describe FromAddress and FromDisplayName. Fixed in 06e5acb8f: Purpose names both settings. Design says they belong to the configured sender, that the setters reject CR and LF, and that development pickup always writes From: no-reply@localhost. This matches the code.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/mail/non-transactional-send-guard-tests.cs:34

Opportunity. Message and store tests sat in the unsubscribe-guard class. Fixed in 06e5acb8f: EmailMessage_Given_, EmailMemoryStores_Given_ and NonTransactionalSendGuard_Given_ are separate registered classes and the Design region describes all three. No test case or assertion was removed.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/libraries/timewarp-mail/mail-options.cs:26

Violation, constructed. An empty FromAddress or FromDisplayName throws during options binding instead of meaning unset, because the setters call EmailMessage.Header, which rejects blank values. Trigger (constructed): Mail:FromAddress set to an empty string; no appsettings file in the repository sets either key. Impact: reading MailOptions would throw, so the feedback handlers could not be resolved. Fix: reject only CR and LF and treat blank as unset, with a binding test for an empty value. Constructed trigger, recorded once; does not block. Task 726-003 covers the From settings for the live adapters.

## Reviewer summary

Round 2 reviewed the fix commit 06e5acb8f (fa30ce936..1c112ef62) against the five findings left open in round 1. All five are fixed, I found no new defects, and nothing is open.

- M1: the architecture package model now contains the Mail package and its three edges, which match the project references. The implementer recorded a passing architecture-conformance-tests run.
- M2: the analyzer-exception scan excludes the mail library, and a new test compares library exclusions with template.json.
- M3: the stale package and pin counts are gone. The counts that remain (12 pins, 13 packages) are correct.
- M4: the MailOptions regions describe the From settings and the fixed development identity.
- M5: message, memory-store and guard tests have separate registered classes, with no test case or assertion removed.
- M6 stays wontfix: a blank FromAddress or FromDisplayName throws when options bind, but no appsettings file sets either key. Task 726-003 covers the From settings for the live adapters, though its card does not mention blank values.

The implementer restatement matches the task, so there is no misread to record. I ran no build, test or audit; this rests on reading the diff and the recorded results, which cover the fix. I added the review disposition (accepted-exceptions) to work.md and left it unstaged for the host.

The branch was 3 commits behind its base at the start of this round. The newer origin/master commits I listed are kanban landings.
