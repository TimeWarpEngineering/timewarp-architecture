# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: e5db835a6e125923116a5d9502d6b68d0ff5af38..de5fa9d4e08cdb121cffe8944cc63a38c303ea45
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/libraries/timewarp-mail/email-message.cs:79

Violation, fixed in round 2. The List-Unsubscribe-Post header was sent as "One-Click" instead of the RFC 8058 key/value pair. It is now "List-Unsubscribe=One-Click", and a test posts the emitted value to the endpoint. Untouched by the round 3 delta.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/web-server-open-api-excluded-routes.cs:52

Violation, fixed in round 2. Hand-mapped mail routes were missing from the OpenAPI exclusions. The status routes are deleted and POST /Mail/Unsubscribe is listed. web-server-integration-tests passed in CI run 53151034045. Untouched by the round 3 delta.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/platform/mail/mail-endpoints-server.cs:36

Violation, fixed in round 2. The one-click endpoint refused multipart/form-data. It now accepts both form encodings, with a multipart test. Untouched by the round 3 delta.

### M4 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/mail/pages/UnsubscribePage.razor:12

Violation, fixed in round 2. A person who confirmed the opt-out landed on a blank page. The form now ends on a visible success or invalid-link message, while mailbox clients still get an empty 200. Untouched by the round 3 delta.

### M5 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-infrastructure-tests/ef-mail-preferences-tests.cs:14

Violation, fixed in round 2. The PostgreSQL mail store and its registration had no tests. Both now have tests, and web-infrastructure-tests passed in CI run 53151034045. Untouched by the round 3 delta.

### M6 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/mail/pages/MailPage.razor:12

Violation, fixed in round 2. MailPage called HttpClient directly and posted a raw form. It now dispatches MailState actions over generated contracts, and TWA0026 covers Razor declaration files. The authentication scheme on those contracts is a separate finding, M11.

### M7 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/mail/pages/MailPage.razor:29

Opportunity, fixed in round 2. The mail pages did not match the other admin pages. The screenshots opened again this round show Fluent controls, aligned labels and values, and a seconds-precision UTC time.

### M8 — Severity: suggestion — Status: fixed

- Location: source/libraries/timewarp-mail/email-file-writer.cs:9

Opportunity, fixed in round 2. The fence wrote only To, Subject and the text body. Development pickup and the fence now share EmailFileWriter, which writes a complete .eml. Untouched by the round 3 delta.

### M9 — Severity: nit — Status: fixed

- Location: source/libraries/timewarp-mail/mail-options.cs:9

Opportunity, fixed in round 2. The Design region gave outdated sender guidance and omitted the fence settings. It now describes keyed live transports, the fenced default, the allowlists and FenceDirectory. Untouched by the round 3 delta.

### M10 — Severity: nit — Status: wontfix

- Location: source/container-apps/web/projects/web-spa/features/admin/mail/mail-state/mail-state.read-mail.cs:13

Opportunity. The page-load action ReadMail is a Human [CatalogAction], so the Ctrl-K palette offers it as a command. Trigger (produced): an administrator runs it away from /Admin/Mail. Impact: the settings load into state and nothing visible happens. Fix: replace the attribute with [CommandPaletteOptOut("Page load for Admin → Mail.")]. Recurrence: none needed for one case. Wontfix, decided in round 2: the command is read-only and limited to administrators, and the Mail page entry is in the same palette. The catalog test now also lists this action, so a later change must update that list.

### M11 — Severity: bug — Status: open

- Location: source/container-apps/web/features/agent-links/agent-link-delegation-tests.cs:234

Violation: the check was weakened to make it pass. The weakened test is AgentLinkDelegationReach_Given_.DelegablePolicy_Should_AcceptTheAgentScheme. It failed in CI run 53151034045 because ReadMail and SendTestMail use admin.access, a delegable permission, but accept only IdentitySession. The fix pass left the contracts alone and added both types to the test's browserOnly exemption. The Design region of authentication-scheme-names-contracts.cs says every contract whose policy is a delegable permission id uses SessionOrAgentToken, and it lists the exceptions; mail is not one. Task 409 requirement 6 says the same. The directory sync exemption rests on an explicit browser-session requirement in task 719. Task 726-002 and RFC 726 say only that the permission is the existing administrator permission. The new comment and work.md state that mail needs a browser session but give no reason. Trigger (produced): an administrator grants a linked agent admin.access, and the agent calls GET api/admin/mail or POST api/admin/mail/test. Impact: the grant editor offers a right that these endpoints refuse. They are the only contracts with the admin.access policy, so granting it reaches no endpoint. Fix: set AuthenticationSchemes to AuthenticationSchemeNames.SessionOrAgentToken at read-mail-contracts.cs:8 and send-test-mail-contracts.cs:8. Neither handler reads the browser session. Remove the two mail entries and the mail comment line from the test, add PermissionIds.AdminAccess to expectedReachable, and correct the Mail tag text at web-server-open-api-tags.cs:48, which says a browser session is needed. The SPA catalog visibility can stay Human. If browser-only access is really intended, record who decided it and why in both mail contracts' Design regions and in the exception list in authentication-scheme-names-contracts.cs, then keep the exemption. Recurrence: the existing test already guards this once the exemption is gone.

## Reviewer notes

I reviewed the delta since round 2, a682e6227..de5fa9d4e: three source and test files plus the kitchen record. I also read the code it reaches: the mail contracts and handlers, the delegation rules, the authentication scheme Design region, the directory sync precedent, the OpenAPI tags and the failed CI log.

The CI run failed for three reasons. SmokeNoPostgres could not compile the mail handlers because the TimeWarp.Mail import was postgres-only; moving the import is the right fix. The action catalog test did not expect the two new mail actions; adding them with visibility and permission assertions is a correct update. The delegation test reported that the two mail contracts refuse linked agents. That test was doing its job, and the pass exempted the contracts instead of fixing them or recording a reason. That is M11.

M1 to M9 stay fixed and M10 stays wontfix, since the delta does not touch their code. The recorded Results cover the build, both changed test files and SmokeNoPostgres. SmokeDefault has no recorded rerun after this pass, so CI has to confirm it.

I opened both required screenshots. The Mail page title matches its two sections, the inspection-sink notice is present and the copy is clear. The Unsubscribe page says what stops and what continues, and has one obvious button. Spacing is slightly tight under the recipient field and above the Unsubscribe button, which I did not raise as a finding.

The goal restatement matches the task, so there is no misread to record.
