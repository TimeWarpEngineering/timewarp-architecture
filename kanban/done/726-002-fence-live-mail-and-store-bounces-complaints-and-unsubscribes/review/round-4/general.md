# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: de5fa9d4e08cdb121cffe8944cc63a38c303ea45..e8cdc64e8c7243ab126e093b3849691c1a1e6173
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/libraries/timewarp-mail/email-message.cs:79

Violation, fixed in round 2. The List-Unsubscribe-Post header was sent as "One-Click" instead of the RFC 8058 key/value pair. It is now "List-Unsubscribe=One-Click", and a test posts the emitted value to the endpoint. Untouched by the round 4 delta.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/web-server-open-api-excluded-routes.cs:52

Violation, fixed in round 2. Hand-mapped mail routes were missing from the OpenAPI exclusions. The status routes are deleted and POST /Mail/Unsubscribe is listed. Untouched by the round 4 delta.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/platform/mail/mail-endpoints-server.cs:36

Violation, fixed in round 2. The one-click endpoint refused multipart/form-data. It now accepts both form encodings, with a multipart test. Untouched by the round 4 delta.

### M4 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/mail/pages/UnsubscribePage.razor:12

Violation, fixed in round 2. A person who confirmed the opt-out landed on a blank page. The form now ends on a visible success or invalid-link message, while mailbox clients still get an empty 200. Untouched by the round 4 delta.

### M5 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-infrastructure-tests/ef-mail-preferences-tests.cs:14

Violation, fixed in round 2. The PostgreSQL mail store and its registration had no tests. Both now have tests. Untouched by the round 4 delta.

### M6 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/mail/pages/MailPage.razor:12

Violation, fixed in round 2. MailPage called HttpClient directly and posted a raw form. It now dispatches MailState actions over generated contracts, and TWA0026 covers Razor declaration files.

### M7 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/mail/pages/MailPage.razor:29

Opportunity, fixed in round 2. The mail pages did not match the other admin pages. The screenshots opened again this round show Fluent controls, aligned labels and values, and a seconds-precision UTC time.

### M8 — Severity: suggestion — Status: fixed

- Location: source/libraries/timewarp-mail/email-file-writer.cs:9

Opportunity, fixed in round 2. The fence wrote only To, Subject and the text body. Development pickup and the fence now share EmailFileWriter, which writes a complete .eml. Untouched by the round 4 delta.

### M9 — Severity: nit — Status: fixed

- Location: source/libraries/timewarp-mail/mail-options.cs:9

Opportunity, fixed in round 2. The Design region gave outdated sender guidance and omitted the fence settings. It now describes keyed live transports, the fenced default, the allowlists and FenceDirectory. Untouched by the round 4 delta.

### M10 — Severity: nit — Status: wontfix

- Location: source/container-apps/web/projects/web-spa/features/admin/mail/mail-state/mail-state.read-mail.cs:13

Opportunity. The page-load action ReadMail is a Human [CatalogAction], so the Ctrl-K palette offers it as a command. Trigger (produced): an administrator runs it away from /Admin/Mail. Impact: the settings load into state and nothing visible happens. Fix: replace the attribute with [CommandPaletteOptOut("Page load for Admin → Mail.")]. Recurrence: none needed for one case. Wontfix, decided in round 2: the command is read-only and limited to administrators, and the Mail page entry is in the same palette.

### M11 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/agent-links/agent-link-delegation-tests.cs:234

Violation, fixed in round 4. The delegation test had been given an exemption so that ReadMail and SendTestMail could keep refusing linked agents. Both contracts now use AuthenticationSchemeNames.SessionOrAgentToken with the admin.access policy. The two mail exemptions and their comment are removed, PermissionIds.AdminAccess is in expectedReachable, and the OpenAPI Mail tag names linked agents. Neither handler reads the browser session. The recorded Results show all 12 delegation tests and SmokeDefault passing.

### M12 — Severity: nit — Status: wontfix

- Location: source/container-apps/web/features/identity/authentication-scheme-names-contracts.cs:47

Opportunity. The Reach paragraph in the Design region lists the contracts that use SessionOrAgentToken (profile, settings, admin roles and principals, feedback). Mail now uses it too and is not listed. Trigger (produced): a maintainer reads the list to see what a linked agent can reach. Impact: the examples are incomplete, but the rule in the same sentence (every contract whose policy is a delegable permission id) is correct. Fix: add mail to the list, or delete the list and keep the rule. Recurrence: AgentLinkDelegationReach_Given_ already enforces the rule. Wontfix, decided in round 4: the gap is in examples only and does not justify another fix pass.

## Reviewer notes

Scope: the delta since round 3, de5fa9d4e..e8cdc64e8. It changes four product files, 5 insertions and 8 deletions.

Correctness: both mail contracts now list the browser session, mock session and agent token schemes and keep the admin.access policy. I read both handlers. They use only mail options, the two stores, the sender and the process-local test status, so neither depends on the browser session. The policy still decides access, so an agent token without an admin.access grant is refused. A test send by an agent uses the same sender pipeline, so the allowlist fence and suppression checks still apply.

Tests: the mail exemptions are removed and admin.access is added to the expected reachable permissions. Only the three directory sync exceptions from task 719 remain.

Documentation in code: the OpenAPI tag text matches the new behavior. The Design region that explains the scheme list omits mail from its examples. That is M12, a nit recorded as wontfix.

Goal check: the implementer restatement matches the task, and its fix pass 4 note matches the existing administrator permission the task names. No misread to record.

Recorded gates: the Results cover the build, the delegation runfile, SmokeDefault and the audit for this pass. SmokeNoPostgres was last run in fix pass 3. This delta adds no postgres-dependent code, so that is enough.

Pages: /Admin/Mail has a matching title, aligned settings, a clear inspection-sink warning and a readable last-test line. The unsubscribe page has a clear title, one sentence on what stops and what continues, and one button. Both read well as product pages.

Conclusion: M11 is fixed and nothing is open.
