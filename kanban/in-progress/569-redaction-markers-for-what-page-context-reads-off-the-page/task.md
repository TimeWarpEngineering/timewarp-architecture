# Redaction markers for what page_context reads off the page

## Description

`page_context` returns a text summary of the page body via the page walk in
`services/page-surface-js-module.cs`. Nothing lets a component keep a region or a value out of
what the agent reads.

Add two markers the walk honors:

- `data-agent-hidden` — skip the element and its subtree.
- `data-agent-secret` — include the element but replace its value/text with `[redacted]`.

Apply them where secrets or personal data render today (xAI key status/suffix, passkey
details, any email or token display), and document them for component authors.

Prior art: vercel-labs/ui (UI SDK) uses the same two attribute names.

## Checklist

- [x] Page walk honors both markers
- [x] Mark existing sensitive regions
- [x] Tests (page walk unit test, and a page_context integration test)
- [x] Developer doc / skill note for component authors

## Goal (implementer restatement)

page_context reads a text summary off `.twe-page__body` (headings, summary text, buttons, forms,
list items) through `page-surface.ts`. A component has no way to keep a value out of it. Add two
attribute markers the walk honors everywhere it reads text:

- `data-agent-hidden`: the element and everything under it are skipped (no text, heading, button,
  form, field, or item comes from it).
- `data-agent-secret`: the element still counts (a heading, button, item, or field name is still
  listed), but any text under it reads as `[redacted]`.

Acceptance:

- The walk honors both markers in headings, summary, buttons, forms (fields too), and items,
  including nested and inherited cases.
- The places that render secrets or personal data inside the page body carry a marker: the xAI key
  status line on Admin → AI (suffix and setter id), the personal xAI key suffix on Profile (both the
  configured sentence and the needs-replacement tail), the passkey fingerprint in the credential
  list, and every email the walk reads: the profile email on the admin principal page and the
  Email column of the principals list.
- A browser test runs the real `page-surface.js` walk over a fixture, and a browser test calls the
  real page_context tool on a page with a saved key and a passkey and finds no secret text.
- Component authors find the rule in a skill (tw-blazor) and in the walk's Design region.

## Review

- Round 1: Blocked — open M1, M2
- Fix pass for round 1: M1 and M2 fixed (see `review/round-1/merged.md` disposition notes)
- Round 2: Done
## Notes

Follow-up from task 490 (Related follow-ups), 2026-11-14.

## Results

The page_context walk (`page-surface.ts`) now honors two markers. `data-agent-hidden` drops an
element and its subtree from every part of the summary (headings, summary text, buttons, forms and
fields, items). `data-agent-secret` keeps the element but reads all text under it as `[redacted]`,
inherited down the tree and across open shadow roots. Text is read by a node walk instead of
`textContent`, so a marked descendant is replaced in its ancestors' text too, and a textarea's
text (its value) is no longer read. Marked sites: the xAI key status meta on Admin → AI (new
`IntegrationCard.MetaSecret`, since it names the key suffix and the setter id), the passkey
fingerprint, the revoke confirmation sentence, and the context line when it carries an account
hint (email) in `CredentialList`, the profile email on the admin principal page, the Email column
of the principals list, and the personal xAI key suffix in the Profile status sentence (configured
and needs-replacement; "No key stored." stays readable). The
tw-blazor skill tells component authors which marker to use and where. The in-memory secret store
the clear-key browser test used is now a shared test file so the new test can save a key.

### How to validate

Smoke: `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/page-context-redaction-playwright-tests.cs`

Expect: `Walk_Should_Skip_Hidden_And_Redact_Secret` passes (the real page-surface.js over a fixture
with nested, inherited, and shadow-root markers; the `PAGE-SURFACE-REDACTION` line shows the
summary). `PageContext_Should_Redact_Fingerprint_Key_Suffix_And_Email` passes: it calls the
registered page_context WebMCP tool on /Settings, /Admin/AI, /Profile, /Admin/Principals, and
/Admin/Principals/{id}, and the `PAGE-CONTEXT-REDACTION` lines show `[redacted]` where the
fingerprint, `…5821` site key suffix, and email render on screen; the `…7342` personal key suffix
is absent on /Profile. page_context caps its summary at 2000 characters and the Profile language
list fills that before the xAI section, so the `PAGE-SURFACE-SECTION` line runs the same walk over
the rendered xAI section and shows `Configured, ends in … [redacted] .`.

Gates:

- `./bin/dev build`: passed (0 warnings, 0 errors). Fix pass for review round 1: passed again.
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/page-context-redaction-playwright-tests.cs`: passed (2/2). Fix pass for review round 1 (adds /Profile and /Admin/Principals): passed (2/2).
- `tests/container-apps/web/web-spa-playwright-tests/global-usings.cs` (fix pass: `OneOf` and `AgentChats.Application` for the test key probe) is not a test file; the build covers it.
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/clear-xai-api-key-playwright-tests.cs`: passed (2/2; edited to use the shared `MemoryProtectedSecretStore`).
- These are project-based Playwright tests (no `#if !JARIBU_MULTI` runfile guard); CI runs the Playwright suite nightly.
- `./bin/dev lint-skills`: passed (17/17; tw-blazor changed).
- No package reference changed, so `dev deps check` does not apply.

Evidence (rendering is unchanged; the markers are attributes only):

- [evidence/settings.png](evidence/settings.png)
- [evidence/admin-ai.png](evidence/admin-ai.png)
- [evidence/admin-principals-id.png](evidence/admin-principals-id.png)
- [evidence/integration-card.png](evidence/integration-card.png) (IntegrationCard, on /Admin/AI)
- [evidence/ai-page.png](evidence/ai-page.png) (AiPage, /Admin/AI)
- [evidence/principal-detail-page.png](evidence/principal-detail-page.png) (PrincipalDetailPage, /Admin/Principals/{id})
- [evidence/credential-list.png](evidence/credential-list.png) (CredentialList, on /Settings)
- [evidence/profile.png](evidence/profile.png) (/Profile, review round 1 M1)
- [evidence/profile-page.png](evidence/profile-page.png) (ProfilePage, /Profile)
- [evidence/admin-principals.png](evidence/admin-principals.png) (/Admin/Principals, review round 1 M2)
- [evidence/principals-page.png](evidence/principals-page.png) (PrincipalsPage, /Admin/Principals)
- [evidence/readme.md](evidence/readme.md)

### Review

Round 1 (general, effort 2): M1 and M2, both bug, both fixed in the fix pass. M1: the Profile xAI key suffix is marked `data-agent-secret` in the configured sentence and the needs-replacement tail. M2: the principals list Email cell is marked `data-agent-secret`. `review/round-1/merged.md` is the round 1 ledger.

Round 2 (general, effort 2) re-checked that fix. Disposition: **clean**. Final counts: bug 2 fixed, 0 open, 0 wontfix; suggestion 0; nit 0. No new findings. Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Learnings

- Misread (round 1): the first `## Goal (implementer restatement)` limited the marked sites to the Admin → AI status line, the credential-list fingerprint, and the email on the admin principal page. The task also says to mark the xAI key status and suffix, and any email the walk reads. The profile page status sentence and the principals list email column were that gap (M1 and M2). The fix pass restated the goal so it includes both sites. Round 2 checked that restatement against the task: the marker rules match, and the listed sites are the Admin → AI status line, the profile suffix, the passkey fingerprint, and those two emails. `page-surface.ts` is the walk; `page-surface-js-module.cs` imports it.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session f30bdbfd-5298-4698-accc-a3806716fa63, max-turns 500, Done — 2026-12-05T15:22:57Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session abc62ba7-f8df-47d3-83bc-1ff7e927064c, max-turns 500, Done — 2026-12-05T15:23:34Z
- Review oracle: grok (Cursor), general, effort 2, round 1, 2026-12-05. Open findings M1, M2.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 9ecb4dd0-c3e4-423d-ac34-f49c6b0ee9b5, max-turns 120, artifacts general.md, merged.md — 2026-12-05T15:37:56Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 95dcb08c-1d1c-4a82-ba0a-1d556201b7d4, max-turns 500, Done — 2026-12-05T15:47:33Z
- Review oracle: grok (Cursor), general, effort 2, round 2, 2026-12-05. Disposition clean. No open findings. Artifacts: `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.
