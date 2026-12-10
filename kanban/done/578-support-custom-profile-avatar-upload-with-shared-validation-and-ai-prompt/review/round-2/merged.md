# Round 2 — merged findings
**Date:** 2026-12-10
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 0 | 2 |

## Evidence

Viewed `evidence/profile-page.png` (route `/Profile`, signed in as "Member", custom orange avatar
uploaded, prompt disclosure open, copy button showing "Copied").

- **Title against content:** the page title "Profile" and the breadcrumb Home / Profile match the
  page. The orange picture shows on the page, in the header avatar, and in the shell user card, so
  the upload reaches the shell.
- **Placement:** fixed since round 1. The picture now sits under its own "Profile picture" heading
  with the description "Shown on this page and in the sidebar. Choose your own picture or keep the
  generated one." The profile form's own section heading starts below the divider at the bottom of
  the capture. The card title "Profile" above both sections was there before this task.
- **Copy:** the requirements line "PNG, JPEG, or WebP. Square (1:1), 128–512 px, 256 KB max." and
  the buttons "Upload avatar", "Reset to default", and "Copied" are clear. The prompt names every
  limit, both format spellings with content types, the EXIF/camera/GPS instruction, and the
  circular-crop guidance. The computed text matches the round-1 literal text word for word.

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:189
- Description: The avatar block had no heading and sat between two "Profile" headings.
- Source: general (round 1)
- Disposition notes: fixed in f324b6036. Own "Profile picture" `FormSection`; screenshot retaken and checked above.

### M2 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/features/profile/profile-avatar-rules-contracts.cs:50
- Description: Refusal details hard-coded "256 KB" and the format list.
- Source: general (round 1)
- Disposition notes: fixed in f324b6036. `SizeLimitPhrase`, `AllowedFormats`, and `AllowedFormatsPhrase` feed every detail, the summary, and the prompt; tests assert the computed text.

### M3 — Severity: suggestion — Status: fixed
- File: tests/container-apps/web/web-server-integration-tests/features/profile/profile-avatar-endpoint-tests.cs:66
- Description: No 403, Kestrel-size 413, or page-avatar src tests.
- Source: general (round 1)
- Disposition notes: fixed in f324b6036. The test host is real Kestrel, so the 4×MaxBytes case exercises the `BadHttpRequestException` branch.

### M4 — Severity: nit — Status: wontfix
- File: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:152
- Description: Page and action both run the checker.
- Source: general (round 1)
- Disposition notes: wontfix (review oracle, round 1). Correct behavior; follows the `FeedbackListPage` pattern.

### M5 — Severity: nit — Status: wontfix
- File: source/container-apps/web/projects/web-spa/features/profiles/profile-state/profile-state.copy-profile-avatar-prompt.cs:47
- Description: "Copied" label stays for the session.
- Source: general (round 1)
- Disposition notes: wontfix (review oracle, round 1). Cosmetic; copy still works when clicked again.

## Duplicates / conflicts

- None. No new findings in round 2.

## Misread check

Unchanged from round 1. The restatement matches the task; the root-relative avatar URL is an
intended, documented change. No `## Learnings` entry.

## Recorded gates

`## Results` records, for the fix pass, `./bin/dev build` (0/0), the avatar rules test, the
avatar endpoint tests (5 tests), the Playwright avatar test, and the profile page prefill test
(covers the edited `ProfilePage.razor`). `regenerate-generated` and `template-smoke --matrix`
were not rerun, with the stated reason that no route, grammar, or `#if` region changed. The diff
confirms that. No gate was re-run by the reviewer, and no targeted command was used.
