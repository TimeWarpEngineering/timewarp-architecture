# Round 1 — general
**Date:** 2026-12-05
**Scope reviewed:** branch vs merge-base `d2561135e` (page-surface walk, marker call sites, tw-blazor note, Playwright redaction tests) and the four evidence screenshots named in the review prompt. Compared with the original task and with `## Goal (implementer restatement)`.

## Summary

The walk in `page-surface.ts` honors both markers. `data-agent-hidden` drops the element and its subtree. `data-agent-secret` keeps the element and reads its text as `[redacted]`, including a marked descendant inside an ancestor's text, and the flag crosses an open shadow root. The Design region and the tw-blazor note match that behavior. Admin → AI's key status line, the credential fingerprint, a credential context line that carries an account hint, the revoke confirmation (it includes the fingerprint), and the admin principal email are marked. The recorded build, the 2/2 redaction test, the 2/2 clear-key test, and lint-skills cover that work.

Two places the task names still render the secret as ordinary page-body text. The profile page's xAI status sentence includes the key suffix with no marker. The principals list renders each email as cell text with no marker. The restatement narrowed the task to the admin card, the credential fingerprint, and the detail-page email, so those two sites were left out. The recorded page_context test never opens them.

## Issues

### Issue 1 — Severity: bug
- File: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:255
- Description: `KeyStatusLine` (lines 55–71) is the personal xAI key status. When a key is stored, or when a stored key needs replacement and a suffix exists, the sentence includes `ends in …{suffix}` and is rendered in `<p data-qa="UserXaiApiKeyStatus">` inside `.twe-page__body`. Nothing on that paragraph carries `data-agent-secret`, so the walk's `readText` copies the suffix into the page summary. Admin → AI marks the same kind of sentence through `IntegrationCard.MetaSecret`. The task asks for the xAI key status and suffix, and the profile page is the other place that sentence renders. `PageContext_Should_Redact_Fingerprint_Key_Suffix_And_Email` visits `/Profile` only to type an email into the profile form. It never saves a personal key and never asserts that a suffix is absent from page_context on `/Profile`. The recorded 2/2 run does not cover this line. Profile page facts echo the profile email on purpose so a replace-whole update can repeat it. They do not carry the key suffix. The suffix leak is the status paragraph.
- Suggestion: Mark the suffix itself, in both the configured sentence and the needs-replacement tail, with `data-agent-secret` on the smallest element that holds it (the walk fixture's `Key ends in <span data-agent-secret>…</span>` shape). Leave "No key stored." readable. There is no status badge on this page, so marking the whole paragraph would also hide a line that contains no suffix. Extend the page_context test to store a personal key and assert the suffix is absent from page_context on `/Profile` while the status sentence is on screen.
- Status: open

### Issue 2 — Severity: bug
- File: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalsPage.razor:121
- Description: The Email column renders `@OrDash(context.Email)` as text inside `TimeWarpPage`, so it sits in `.twe-page__body`. The detail page marks the same email (`PrincipalDetailPage.razor` wraps it in `<span data-agent-secret>`). The list does not. The task says to mark any email the walk can read. A principals list with one row puts that address in the summary. The page_context test asserts the address is absent on `/Admin/Principals/{id}` and never calls page_context on `/Admin/Principals`. Display names on the same grid stay readable, which matches the detail page.
- Suggestion: Wrap the email cell value in `<span data-agent-secret>`, the same way the detail page wraps `AdminPrincipalEmail`. Extend the page_context test, which already saves `ada.redaction@example.test`, to open `/Admin/Principals` and assert that address is absent and `[redacted]` is present.
- Status: open
