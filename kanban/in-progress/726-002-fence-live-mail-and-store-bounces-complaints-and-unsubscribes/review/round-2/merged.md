# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 12db463cfbf5b30a6cca00e89696385ce7169aa8..7f055c2b3d1b51d5b57685fcea082fe92775696b
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 6 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-mail/email-message.cs:79

Violation, fixed. The List-Unsubscribe-Post header was sent as "One-Click" instead of the RFC 8058 key/value pair. It is now "List-Unsubscribe=One-Click". The sender guard test asserts that value, and one-click-tests.cs posts the emitted header value verbatim and expects an empty 200.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/web-server-open-api-excluded-routes.cs:52

Violation, fixed. Three hand-mapped mail routes were missing from the OpenAPI exclusions. The two /mail/status routes are deleted. POST /Mail/Unsubscribe is listed using the same path constant as the Map call. Results record the route coverage test passing.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/mail/mail-endpoints-server.cs:36

Violation, fixed. The one-click endpoint refused multipart/form-data. The content-type comparison is gone; the handler checks HasFormContentType and the form value. one-click-tests.cs posts multipart twice and expects an empty 200 each time.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/mail/pages/UnsubscribePage.razor:12

Violation, fixed. A person who confirmed the opt-out landed on a blank page. The visible form now sends a confirm field and redirects to a success or invalid-link message, while mailbox clients still get an empty 200. A missing token shows the invalid-link message with no button. Human_Confirmation_Should_Show_The_Result covers a valid and a damaged token, and the copy now says account and security messages.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/ef-mail-preferences-tests.cs:14

Violation, fixed. The PostgreSQL mail store and its registration had no tests. ef-mail-preferences-tests.cs now covers repeat writes, address normalisation and independent suppression and opt-out on a migrated database. mail-registration-tests.cs covers registration with and without a connection, including the Unrestricted refusal. Both are excluded from the template when postgres is off.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/mail/pages/MailPage.razor:12

Violation, fixed. MailPage called HttpClient directly and posted a raw form. It now dispatches MailState actions over the generated ReadMail and SendTestMail contracts, both under AdminAccess. The hand-mapped routes and antiforgery fields are deleted. TWA0026 now analyzes *_razor.decl.g.cs files, with a test for GetFromJsonAsync in a Razor declaration.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/mail/pages/MailPage.razor:29

Opportunity, fixed. The mail pages did not match the other admin pages. The refreshed screenshots show Fluent controls, aligned labels and values, a seconds-precision UTC time, and "Unused by Development" for the From address. The last send is returned as a timestamp plus an outcome.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-mail/email-file-writer.cs:9

Opportunity, fixed. The fence wrote only To, Subject and the text body. Development pickup and the fence now share EmailFileWriter, which writes a complete .eml with the original To. The fence test asserts the HTML body and the attachment appear in the file.

### M9 — Severity: nit — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-mail/mail-options.cs:9

Opportunity, fixed. The Design region gave outdated sender guidance and omitted the fence settings. It now describes keyed live transports, the exact Unrestricted value, the fenced default, the allowlists, and a FenceDirectory separate from PickupDirectory.

### M10 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/mail/mail-state/mail-state.read-mail.cs:13

Opportunity. The page-load action ReadMail is a Human [CatalogAction], so the Ctrl-K palette offers it as a command. Trigger (produced): an administrator runs it from any page other than /Admin/Mail. Impact: the settings load into state and nothing visible happens. The other page-load actions I checked opt out of the palette, including ReadDirectory and FetchPrincipals. Fix: replace the attribute with [CommandPaletteOptOut("Page load for Admin → Mail.")]. Recurrence: none needed for one case. Wontfix: the command is read-only and limited to administrators, and the Mail page entry is in the same palette, so it does not justify another fix pass.

## Evidence

- admin-mail.png
- mail-unsubscribe.png
- mail-unsubscribe-success.png

## Reviewer summary

Round 2 reviewed the fix pass, 12db463cf..7f055c2b3, for task 726-002. All nine round 1 findings are fixed and nothing is open. I raised one new nit (M10) and marked it wontfix, so the outcome is accepted-exceptions.

What now holds:
- One-click unsubscribe sends the correct RFC 8058 header value and accepts both form encodings. A test posts the emitted header value back to the endpoint.
- A person who confirms an opt-out sees a success or "not valid" message. Mailbox clients still get an empty 200.
- The admin mail page uses generated contracts and state actions behind the administrator permission.
- The PostgreSQL mail store and its registration have tests.
- Fenced mail is saved as a complete .eml file.

Command I ran: `./bin/dev test --project web-infrastructure-tests --filter-method Tables_and_steps_are_complete`. I suspected the new `mail.preferences` table was missing from the account-merge coverage test. The run matched zero tests, so it neither passed nor failed the suspicion. Listing the built test assembly showed the method is not discovered. I did not run a full build, full test run or audit; for those I relied on the implementer's recorded Results.

Follow-ups outside this change, not filed as findings:
- `Tables_and_steps_are_complete` in account-merge-tests.cs never runs, probably because it returns void instead of Task. Its table list already lacks `identity.directory_sync`, and now `mail.preferences` too. Mail preferences are keyed by address, so no merge step looks necessary, but the check is not protecting anything.
- Several other convention analyzers still skip `*_razor.decl.g.cs` files, the gap fixed here for TWA0026. Examples are the ISO date and mediator send analyzers.

Risks: the recorded template smoke runs predate this fix pass, so the PR gate has to confirm the generated app. The branch was 45 commits behind master, and I did not review the merge.

I added the review disposition to work.md and wrote review/disposition.md. Both are unstaged for the host. I changed no product files and found no misread of the task.
