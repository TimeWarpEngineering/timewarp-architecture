# Round 1 — general
**Date:** 2026-12-10
**Scope reviewed:** same as framework (branch vs master), plus `evidence/profile-page.png`

## Summary

The change adds a custom profile picture: a pure C# header checker and prompt shared by the
browser and the server, PUT/GET/DELETE on `api/users/current/profile/avatar`, a separate avatar
store (in memory, or `profiles.profile_avatars` with a cascade foreign key), and `/Profile`
controls. The checker, the bounded read, the store split, and the cache and nosniff headers match
the task. The recorded gates cover the change: build, the named test files, regenerate, and
`template-smoke --matrix`. No correctness bug was found. The open items are where the picture sits
on the page, refusal text that hard-codes the limits the task says must not drift, and test gaps
against two "done" criteria.

Checked and found sound: PNG IHDR read; the JPEG marker walk (bounds-checked lengths, fill bytes,
RST/TEM/SOI skip, the SOF set from the task); WebP chunk walk with odd padding and size overflow
guard; VP8/VP8L/VP8X dimension maths; the server read stops at MaxBytes + 1 and names an exact or
"at least" count; GetProfile reads only the hash column; the EF insert-race fallback; the
UpdateProfile snapshot keeps HasCustomAvatar; template.json excludes the three new
`-infrastructure.cs` files when postgres is off, and the `Profiles.Infrastructure` global using
sits inside the `#if(postgres)` block.

## Issues

### Issue 1 — Severity: suggestion
- File: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:188
- Description: The avatar block moved out of the `FormSection Title="Profile" Description="How
  you appear on this account."` and now sits above it with no heading. In the screenshot the card
  reads "Profile" (card title), then an unlabeled avatar with a muted requirements line and three
  buttons, then a second "Profile — How you appear on this account." heading below it. The picture
  is the main part of "how you appear", but it now sits outside that section, and the page has two
  "Profile" headings around it. When the prompt is open, it pushes that second heading far down.
- Suggestion: Give the avatar block its own heading (for example a `FormSection`
  "Profile picture" with the requirements as its description), or put it back under the "Profile"
  section heading while it stays outside the `EditForm`, so the dirty-tracking reason still holds.
  Retake `evidence/profile-page.png`.
- Status: open

### Issue 2 — Severity: suggestion
- File: source/container-apps/web/features/profile/profile-avatar-rules-contracts.cs:65
- Description: The task's premise is that the rules, the checker, and the prompt "cannot drift".
  `BuildAgentPrompt` and `RequirementsSummary` take KB from `MaxBytes / 1024`, but
  `TooLargeDetail` and `TooLargeAtLeastDetail` hard-code "(256 KB)". The format lists in
  `GifDetail`, `SvgDetail`, `HtmlDetail`, `UnrecognizedDetail`, `RequirementsSummary`, and the
  prompt's "PNG, JPEG, or WebP" are literals, not built from the allow-list. Change `MaxBytes` and
  the refusal text names the old limit. Add a format and the refusal still says "Only PNG, JPEG, or
  WebP". The Design region says the 256 KB spelling is interpolated, which is true only for the
  prompt.
- Suggestion: Build the KB text and the format phrase once from the constants (for example a
  `MaxKilobytes` constant and an `AllowedFormatsPhrase`) and use them in every detail string. Make
  the prompt test assert `$"{MaxBytes / 1024} KB"` rather than the literal "256 KB".
- Status: open

### Issue 3 — Severity: suggestion
- File: tests/container-apps/web/web-server-integration-tests/features/profile/profile-avatar-endpoint-tests.cs:47
- Description: Three "done" criteria are only partly tested.
  (a) "Put, get, and delete enforce the profile permissions" and Requirement 4.2 "authz": the tests
  cover only anonymous 401. Nothing shows that a signed-in principal without `profile.write` gets
  403 on PUT and DELETE, or without `profile.read` on GET.
  (b) The upload endpoint Design says a body well over the cap is stopped by Kestrel
  (`BadHttpRequestException`), and `HandleAsync` turns that into a problem+json 413. The test sends
  exactly MaxBytes + 1, which the handler measures itself, so that catch block never runs.
  (c) "shows the new picture on the page and in the shell card": the Playwright test checks the
  shell card `img` src and only `ToBeVisible` on `[data-qa=ProfileAvatar]`
  (tests/container-apps/web/web-spa-playwright-tests/profile-avatar-playwright-tests.cs:56). The page
  avatar was already visible before the upload, so that check proves nothing about the page.
- Suggestion: (a) Add a 403 case for a signed-in principal missing the permission, using an
  existing role or permission fixture if there is one. (b) PUT a body of several times MaxBytes
  and assert 413 with `application/problem+json`. (c) Assert that the page avatar `img` src contains
  `/api/users/current/profile/avatar` after the upload and starts with `data:image/svg` after the
  reset.
- Status: open

### Issue 4 — Severity: nit
- File: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:152
- Description: The page runs `ProfileAvatarValidator.Inspect` and keeps a page-local
  `LocalAvatarError`. Then `UploadProfileAvatarActionSet.GetRequest` runs the same check and sets
  `ProfileState.AvatarError`. That is two checks and two error sources for one client step.
- Suggestion: Let the page read the bytes and dispatch. The action's check already sets
  `AvatarError` and skips the call.
- Status: open

### Issue 5 — Severity: nit
- File: source/container-apps/web/projects/web-spa/features/profiles/profile-state/profile-state.copy-profile-avatar-prompt.cs:47
- Description: `AvatarPromptCopied` is set to true and is cleared only by `Initialize`, so the
  button reads "Copied" for the rest of the session.
- Suggestion: Clear it on the next avatar action or after a short delay, or accept it as is.
- Status: open
