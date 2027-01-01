# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: fa30ce9367e5960141bf769fa251517df8fba5eb..1c112ef6292cc1516d6adf55721338377533c6ce
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/architecture/architecture-conformance-tests/architecture-package-model.cs:80

Violation. The new project was missing from the architecture package model, so the conformance test would fail. Fixed in 06e5acb8f: the model has the Mail package bound to timewarp-mail and the edges Mail -> Modules, WebApplication -> Mail and WebServer -> Mail, which match the project references in the csproj files. work.md records a passing ./bin/dev test --project architecture-conformance-tests run.

### M2 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/services/analyzer-exception-inventory.directives.cs:306

Opportunity. IsExcludedTree did not exclude timewarp-mail although template.json does. Fixed in 06e5acb8f: the library is in both the prefix checks and the exact-path checks. The new test ExcludedLibraries_Should_StayOutsideTheInventory reads the unconditional source/libraries excludes from template.json and asserts that none is scanned, so a future library cannot be missed the same way.

### M3 — Severity: nit — Status: fixed

- Location: AGENTS.md:46

Opportunity (documentation drift). Package and pin counts were stale in several files. Fixed in 06e5acb8f: the literal counts were removed from AGENTS.md, releasing.md, workflow.yml, the template csproj and the dev-cli Design regions. A search finds no remaining stale count, and the counts still written in the props files and release-packages-tests (12 pins, 13 packages) are correct.

### M4 — Severity: nit — Status: fixed

- Location: source/libraries/timewarp-mail/mail-options.cs:1

Opportunity. The regions did not describe FromAddress and FromDisplayName. Fixed in 06e5acb8f: Purpose names both settings. Design says they belong to the configured sender, that the setters reject CR and LF, and that development pickup always writes From: no-reply@localhost. This matches the code.

### M5 — Severity: nit — Status: fixed

- Location: source/container-apps/web/platform/mail/non-transactional-send-guard-tests.cs:34

Opportunity. Message and store tests sat in the unsubscribe-guard class. Fixed in 06e5acb8f: EmailMessage_Given_, EmailMemoryStores_Given_ and NonTransactionalSendGuard_Given_ are separate registered classes and the Design region describes all three. No test case or assertion was removed.

### M6 — Severity: nit — Status: wontfix

- Location: source/libraries/timewarp-mail/mail-options.cs:26

Violation, constructed. An empty FromAddress or FromDisplayName throws during options binding instead of meaning unset, because the setters call EmailMessage.Header, which rejects blank values. Trigger (constructed): Mail:FromAddress set to an empty string; no appsettings file in the repository sets either key. Impact: reading MailOptions would throw, so the feedback handlers could not be resolved. Fix: reject only CR and LF and treat blank as unset, with a binding test for an empty value. Constructed trigger, recorded once; does not block. Task 726-003 covers the From settings for the live adapters.

## Reviewer notes

Reviewed the fix delta fa30ce936..1c112ef62. Commit 06e5acb8f is the only product change; the other commits change the task kitchen. Each open round 1 finding was checked against the changed code.

The new architecture edges match the project references in web-application, web-server and timewarp-mail. The analyzer inventory exclusion covers both path forms, and its new test takes the library list from template.json. A search for the old package and pin counts found none left. The MailOptions regions agree with the setters and with DevelopmentEmailSender. The test split moved methods between classes and kept every case and assertion.

No check was silenced or weakened, and no new defect was found. The recorded Results cover the delta: build, the two changed test files, the architecture conformance project and the audit. No command was run to test a suspected bug. M1 to M5 are fixed and M6 stays wontfix as a constructed trigger, so the disposition is accepted-exceptions.
