# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: e5db835a6e125923116a5d9502d6b68d0ff5af38..de5fa9d4e08cdb121cffe8944cc63a38c303ea45
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 6 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-mail/email-message.cs:79

Violation, fixed in round 2. The List-Unsubscribe-Post header was sent as "One-Click" instead of the RFC 8058 key/value pair. It is now "List-Unsubscribe=One-Click", and a test posts the emitted value to the endpoint. Untouched by the round 3 delta.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/web-server-open-api-excluded-routes.cs:52

Violation, fixed in round 2. Hand-mapped mail routes were missing from the OpenAPI exclusions. The status routes are deleted and POST /Mail/Unsubscribe is listed. web-server-integration-tests passed in CI run 53151034045. Untouched by the round 3 delta.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/mail/mail-endpoints-server.cs:36

Violation, fixed in round 2. The one-click endpoint refused multipart/form-data. It now accepts both form encodings, with a multipart test. Untouched by the round 3 delta.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/mail/pages/UnsubscribePage.razor:12

Violation, fixed in round 2. A person who confirmed the opt-out landed on a blank page. The form now ends on a visible success or invalid-link message, while mailbox clients still get an empty 200. Untouched by the round 3 delta.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/ef-mail-preferences-tests.cs:14

Violation, fixed in round 2. The PostgreSQL mail store and its registration had no tests. Both now have tests, and web-infrastructure-tests passed in CI run 53151034045. Untouched by the round 3 delta.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/mail/pages/MailPage.razor:12

Violation, fixed in round 2. MailPage called HttpClient directly and posted a raw form. It now dispatches MailState actions over generated contracts, and TWA0026 covers Razor declaration files. The authentication scheme on those contracts is a separate finding, M11.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/mail/pages/MailPage.razor:29

Opportunity, fixed in round 2. The mail pages did not match the other admin pages. The screenshots opened again this round show Fluent controls, aligned labels and values, and a seconds-precision UTC time.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-mail/email-file-writer.cs:9

Opportunity, fixed in round 2. The fence wrote only To, Subject and the text body. Development pickup and the fence now share EmailFileWriter, which writes a complete .eml. Untouched by the round 3 delta.

### M9 — Severity: nit — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-mail/mail-options.cs:9

Opportunity, fixed in round 2. The Design region gave outdated sender guidance and omitted the fence settings. It now describes keyed live transports, the fenced default, the allowlists and FenceDirectory. Untouched by the round 3 delta.

### M10 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/mail/mail-state/mail-state.read-mail.cs:13

Opportunity. The page-load action ReadMail is a Human [CatalogAction], so the Ctrl-K palette offers it as a command. Trigger (produced): an administrator runs it away from /Admin/Mail. Impact: the settings load into state and nothing visible happens. Fix: replace the attribute with [CommandPaletteOptOut("Page load for Admin → Mail.")]. Recurrence: none needed for one case. Wontfix, decided in round 2: the command is read-only and limited to administrators, and the Mail page entry is in the same palette. The catalog test now also lists this action, so a later change must update that list.

### M11 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/features/agent-links/agent-link-delegation-tests.cs:234

Violation: the check was weakened to make it pass. The weakened test is AgentLinkDelegationReach_Given_.DelegablePolicy_Should_AcceptTheAgentScheme. It failed in CI run 53151034045 because ReadMail and SendTestMail use admin.access, a delegable permission, but accept only IdentitySession. The fix pass left the contracts alone and added both types to the test's browserOnly exemption. The Design region of authentication-scheme-names-contracts.cs says every contract whose policy is a delegable permission id uses SessionOrAgentToken, and it lists the exceptions; mail is not one. Task 409 requirement 6 says the same. The directory sync exemption rests on an explicit browser-session requirement in task 719. Task 726-002 and RFC 726 say only that the permission is the existing administrator permission. The new comment and work.md state that mail needs a browser session but give no reason. Trigger (produced): an administrator grants a linked agent admin.access, and the agent calls GET api/admin/mail or POST api/admin/mail/test. Impact: the grant editor offers a right that these endpoints refuse. They are the only contracts with the admin.access policy, so granting it reaches no endpoint. Fix: set AuthenticationSchemes to AuthenticationSchemeNames.SessionOrAgentToken at read-mail-contracts.cs:8 and send-test-mail-contracts.cs:8. Neither handler reads the browser session. Remove the two mail entries and the mail comment line from the test, add PermissionIds.AdminAccess to expectedReachable, and correct the Mail tag text at web-server-open-api-tags.cs:48, which says a browser session is needed. The SPA catalog visibility can stay Human. If browser-only access is really intended, record who decided it and why in both mail contracts' Design regions and in the exception list in authentication-scheme-names-contracts.cs, then keep the exemption. Recurrence: the existing test already guards this once the exemption is gone.

## Evidence

- admin-mail.png
- mail-unsubscribe.png

## Reviewer summary

Round 3 reviewed the CI fix pass (a682e6227..de5fa9d4e) for task 726-002. One new bug, M11, is open, so this needs another fix pass.

What the fix pass did:
- It moved the TimeWarp.Mail import out of the postgres-only block. That resolves the SmokeNoPostgres compile errors in CI run 53151034045.
- It added the two mail actions to the expected action catalog, with assertions on visibility and permission. That is a correct update for two new actions.
- It exempted ReadMail and SendTestMail from the linked-agent delegation test. This is the problem. The test failed because the two contracts refuse linked agents, which the Design region of authentication-scheme-names-contracts.cs and task 409 requirement 6 do not allow. The exemption gives no reason, and neither the task nor the 726 RFC asks for browser-only access.

M1–M9 remain fixed and M10 remains wontfix; the delta does not touch their code.

I ran no build, test, smoke or audit. I read the failed CI log, the diff and the recorded Results, which cover the build, both changed test files and SmokeNoPostgres. SmokeDefault also failed in that CI run, on the same delegation test, and has no recorded rerun after this pass.

Risks:
- GitHub reports PR #948 as conflicting with master, and no checks are reported for its current head (ac7db3484). A trial merge of that commit conflicts only in this task's work.md. The reviewed commit de5fa9d4e merges cleanly but is not pushed yet, so CI has not confirmed this fix pass.
- Master also changed email-message.cs, mail-module.cs and i-email-sender.cs, in comments only.

I added the round 3 status to work.md and left it unstaged for the host. review/disposition.md still describes round 2. I found no misread of the task.

## Reviewer detail

fix pass needed for open findings M11
