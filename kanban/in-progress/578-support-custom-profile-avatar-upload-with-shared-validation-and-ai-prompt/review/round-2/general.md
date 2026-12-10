# Round 2 — general
**Date:** 2026-12-10
**Scope reviewed:** fix commit f324b6036 (round 1 M1, M2, M3), the retaken `evidence/profile-page.png`, and the updated `## Results`

## Summary

The fix pass addresses all three open round-1 suggestions. The avatar controls are now a
"Profile picture" `FormSection` above the profile form (M1). Every refusal detail, the
requirements line, and the prompt build the size and format phrases from `MaxBytes` and the new
`AllowedFormats` list (M2). The endpoint tests add a 403 case for PUT, GET, and DELETE and a
4×MaxBytes 413 problem+json case, and the Playwright test checks the page avatar's src after
upload and after reset (M3). No new defect was found in the delta.

## Verification of prior findings

- **M1 fixed.** `ProfilePage.razor:189` wraps the avatar block in
  `<FormSection Title="Profile picture" …>`. `FormSection` captures unmatched attributes
  (`components/forms/FormSection.razor:16`), so `data-qa="ProfileAvatarSection"` reaches the
  `section`. The removed `margin-bottom` is covered by the section spacing. The screenshot shows
  the heading and description directly above the picture.
- **M2 fixed.** `profile-avatar-rules-contracts.cs:50-69` adds `AllowedFormats`,
  `AllowedContentTypes` derived from it, `SizeLimitPhrase`, `AllowedFormatsPhrase`, and
  `AllowedFormatsWithContentTypesPhrase`. `AllowedFormats` is declared before
  `AllowedContentTypes`, so static initialization order is correct. No detail string still names
  "256 KB" or "PNG, JPEG, or WebP" by hand. `TruncatedDetail` and `DimensionsDetail` name no format
  or size, so they need no change. The tests assert the computed phrases, and one pinned assertion
  (`AllowedFormatsPhrase.ShouldBe("PNG, JPEG, or WebP")`) checks the join.
- **M3 fixed.** `profile-avatar-endpoint-tests.cs:66` follows the principals authorization pattern
  (Operator role narrowed to `settings.read` through `IRoleStore`, restored in `finally`).
  `Body_far_over_the_cap_is_413_problem` sends 4×MaxBytes. `TestServerApplication` runs real
  Kestrel (`tests/common/timewarp-testing/test-server-application.cs`, loopback URL), so the body
  trips `MaxRequestBodySize` and reaches the `BadHttpRequestException` branch in
  `UploadProfileAvatarEndpoint.HandleAsync`. The Playwright helper `ProfileAvatarImage` checks the
  avatar URL after upload and the `data:image/svg` src after reset, with a zero-count check for the
  old URL.

## Issues

None.
