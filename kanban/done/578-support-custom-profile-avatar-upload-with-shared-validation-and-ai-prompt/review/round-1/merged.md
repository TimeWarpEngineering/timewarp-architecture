# Round 1 — merged findings
**Date:** 2026-12-10
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 0 | 2 |

## Evidence

Viewed `evidence/profile-page.png` (route `/Profile`, signed in as "Member", custom orange
avatar uploaded, prompt disclosure open).

- **Title against content:** the page title "Profile" and the breadcrumb Home / Profile match the
  content. The uploaded picture shows on the page and in the shell user card (bottom left), and the
  header avatar matches, so the upload reaches the shell as claimed.
- **Copy:** the requirements line "PNG, JPEG, or WebP. Square (1:1), 128–512 px, 256 KB max." and
  the buttons "Upload avatar", "Reset to default", and "Copy prompt for AI" are clear. The prompt
  text names every limit, the EXIF/camera/GPS instruction, and the circular-crop guidance.
- **Placement:** this is the weak point (M1). The avatar block has no heading and sits between the
  card title "Profile" and a second "Profile — How you appear on this account." section heading.
  The open prompt pushes that second heading down, so the picture looks detached from the section
  that describes it.

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:188
- Description: The avatar block sits outside the "Profile — How you appear on this account."
  section with no heading of its own, between two "Profile" headings (see Evidence).
- Suggestion: Give it its own heading (for example a "Profile picture" `FormSection` with the
  requirements as its description), or place it under the Profile section heading and keep it
  outside the `EditForm`. Retake `evidence/profile-page.png`.
- Source: general (Issue 1)
- Disposition notes: fixed. The picture is its own "Profile picture" `FormSection` above the profile form; screenshot retaken.

### M2 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/features/profile/profile-avatar-rules-contracts.cs:65
- Description: `TooLargeDetail` and `TooLargeAtLeastDetail` hard-code "(256 KB)". The format
  phrase "PNG, JPEG, or WebP" is a literal in four refusal details, `RequirementsSummary`, and the
  prompt. Changing `MaxBytes` or the allow-list leaves refusal text that names old limits, which
  breaks the task's no-drift premise. The prompt test asserts the literal "256 KB".
- Suggestion: Build the KB figure and the format phrase once from the constants. Use them in every
  detail string and in the prompt. Assert the computed text in the test.
- Source: general (Issue 2)
- Disposition notes: fixed. `SizeLimitPhrase` and `AllowedFormatsPhrase` (from `AllowedFormats`) feed every detail, `RequirementsSummary`, and the prompt; the tests assert the computed text.

### M3 — Severity: suggestion — Status: fixed
- File: tests/container-apps/web/web-server-integration-tests/features/profile/profile-avatar-endpoint-tests.cs:47
- Description: Coverage gaps against "done" criteria. (a) No 403 test for a signed-in principal
  without `profile.write` (PUT, DELETE) or `profile.read` (GET); only anonymous 401 is covered.
  (b) The Kestrel `BadHttpRequestException` 413 path in `UploadProfileAvatarEndpoint.HandleAsync`
  is never exercised; the test sends exactly MaxBytes + 1. (c) The Playwright test does not check
  that the page avatar's src changes on upload and on reset
  (profile-avatar-playwright-tests.cs:56 only checks `ToBeVisible`).
- Suggestion: Add the 403 case(s), a several-times-MaxBytes PUT that expects a 413 problem+json
  response, and src assertions on `[data-qa=ProfileAvatar]` after upload and after reset.
- Source: general (Issue 3)
- Disposition notes: fixed. 403 test for PUT, GET, and DELETE with a role narrowed to settings.read; a 4×MaxBytes PUT expects 413 problem+json; Playwright checks the page avatar src after upload and after reset.

### M4 — Severity: nit — Status: wontfix
- File: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:152
- Description: The page and `UploadProfileAvatarActionSet.GetRequest` both run the checker, and
  each keeps its own error (`LocalAvatarError`, `ProfileState.AvatarError`).
- Suggestion: Let the action's check be the only one.
- Source: general (Issue 4)
- Disposition notes: wontfix (review oracle). The result is correct, and the page follows the
  existing `FeedbackListPage` file-pick pattern. This is a simplification, not a defect, and is not
  worth a fix pass by itself.

### M5 — Severity: nit — Status: wontfix
- File: source/container-apps/web/projects/web-spa/features/profiles/profile-state/profile-state.copy-profile-avatar-prompt.cs:47
- Description: `AvatarPromptCopied` stays true until `Initialize`, so the button reads "Copied"
  for the rest of the session.
- Suggestion: Reset it on a later action or after a delay.
- Source: general (Issue 5)
- Disposition notes: wontfix (review oracle). Cosmetic. The copy still works when clicked again.

## Duplicates / conflicts

- None. One reviewer; general Issue 3 combines three test gaps that share one fix pass.

## Misread check

The `## Goal (implementer restatement)` matches the task. One intended change from the task text:
the avatar URL is root-relative (`/api/users/current/profile/avatar?v=…`) where the task wrote
`api/users/...`. The contracts Design region states the reason (an `img` on `/Profile` must not
resolve under that page). It is not a misread, so no `## Learnings` entry.

## Recorded gates

`## Results` records `./bin/dev build` (0/0), each touched test file, `regenerate-generated` (no
diff), and `template-smoke --matrix` (all seven variants OK). That covers the change. No gate was
re-run, and no targeted command was used.
