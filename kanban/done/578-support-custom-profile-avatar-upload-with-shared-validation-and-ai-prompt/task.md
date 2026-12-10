# Support custom profile avatar upload with shared validation and AI prompt

## Description

Allow a signed-in user on `/Profile` to replace the default deterministic `TimeWarp.Multiavatar` avatar with a user-provided image (and reset back to the default), enforce identical strict validation rules on both the Blazor WASM client and the server from one shared contract definition, and provide a copyable AI prompt on `/Profile` built directly from those rule constants so users can hand the exact requirements to an agent or image generator without drift. No standalone agent skill is required.

## Goal (implementer restatement)

A signed-in person on `/Profile` can replace the generated Multiavatar with their own square picture, and can put the generated picture back. The same pure C# rules decide what is accepted in the browser and on the server: PNG, JPEG, or WebP only, at most 256 KiB, square, each side from 128 to 512 pixels. Anything else is refused with a message that names what was measured and what is allowed. The server does not resize or re-encode. The bytes are sniffed from the file itself, never from the claimed content type or the file name.

The picture is stored apart from the profile row, so loading the profile does not load the image bytes. Postgres keeps it in `profiles.profile_avatars` and deletes it with the profile. With no database, an in-memory store does the same job. `GET /Profile` data and the shell card both show the custom picture after an upload and the generated picture after a reset, without a reload. Saving the display name or preferences leaves that choice in place.

The profile page shows the limits, a copy button, and the full prompt text. The prompt is built from the same constants the checker uses, and it tells the recipient to strip EXIF, camera, and GPS data and to compose for a circular crop.

This is done when:

- The shared checker accepts boundary PNG, JPEG (baseline and progressive), and WebP (lossy, lossless, and extended) images and rejects empty, oversized, SVG, GIF, HTML, junk, truncated headers, non-square, too-small, and too-large images.
- The prompt text contains every live limit and the metadata instruction.
- Put, get, and delete enforce the profile permissions, return problem details for a bad upload, stream the bytes with nosniff and the cache header the version query selects, and 404 when there is no custom picture.
- Get profile returns the versioned avatar URL when a custom picture is stored, and the Multiavatar data URI otherwise.
- The Postgres store round-trips and deletes the row.
- The profile page rejects a bad file before upload, shows the new picture on the page and in the shell card, copies and reveals the prompt, and resets to the generated picture.
- `./bin/dev build` is clean, the touched tests pass, and a screenshot of `/Profile` is in this task's evidence folder.

## Propagation

likely

## Depends on

- 577

## Requirements

### 1. Shared Avatar Rules & Pure-C# Validator (`web-contracts`)

1. Add `ProfileAvatarRules` and `ProfileAvatarValidator` (or `ProfileAvatarInspector`) in `source/container-apps/web/features/profile/` (`*-contracts.cs`), following the single-source-of-truth pattern established in `source/container-apps/web/features/feedback/feedback-attachment-rules-contracts.cs`:
   - **Allowed formats (raster only):** `image/png`, `image/jpeg`, `image/webp`. Reject SVG, GIF, HTML, and all other types (no active-content/XSS surface for user uploads).
   - **Max file size:** `256 KiB` (`262,144` bytes).
   - **Dimensions & aspect ratio:** Square (`width == height`, `1:1`), minimum `128×128` px, maximum `512×512` px (`512×512` px recommended).
   - **Strict rejection (no server-side resize or re-encoding):** Invalid format, empty payload, byte count over `MaxBytes`, non-square dimensions, or out-of-range dimensions are rejected with clear, actionable error messages naming the measured value and the allowed requirement.
2. Implement pure-C# magic-byte sniffing and image header dimension parsing inside `web-contracts` (zero native or third-party imaging dependencies so the exact same code runs in Blazor WASM and on the server):
   - PNG: signature `\x89PNG\r\n\x1a\n` + `IHDR` chunk dimensions.
   - JPEG: signature `\xFF\xD8\xFF` + SOF marker scan (`SOF0`–`SOF3`, `SOF5`–`SOF7`, `SOF9`–`SOF11`, `SOF13`–`SOF15`) with bounds-checked segment skipping.
   - WebP: `RIFF....WEBP` header + `VP8 ` (lossy), `VP8L` (lossless), and `VP8X` (extended) dimension parsing.
   - Never trust the client-supplied `Content-Type` header or filename extension; always derive the canonical MIME type from magic bytes.
3. Add `ProfileAvatarRules.BuildAgentPrompt()` (in `web-contracts`, built directly from the `ProfileAvatarRules` constants so prompt text and validator rules cannot drift). The generated prompt must specify:
   - Accepted formats (`PNG`, `JPEG`, or `WebP`; no SVG),
   - Recommended and allowed dimensions (`512×512` px recommended, `1:1` square, `128×128` to `512×512` px),
   - Max file size (`256 KB`),
   - Strip all EXIF, camera, and GPS metadata before exporting,
   - Composition guidance for circular avatar crops (centered subject with safe outer margin, strong contrast on both light and dark themes, avoid tiny text).

### 2. Server Endpoints, Contracts & Persistence

1. Add endpoints under `source/container-apps/web/features/profile/`:
   - `PUT api/users/current/profile/avatar` (`[EndpointAuthorize(Policy = PermissionIds.ProfileWrite)]`): hand-written `BaseFastEndpoint` with custom stream binder + `MaxRequestBodySize` + bounded stream read (following `upload-feedback-attachment-endpoint-server.cs` / `feedback-attachment-content-application.cs`). Validates bytes with the shared `ProfileAvatarValidator`, computes a short SHA-256 content hash, stores `(ProfileId, ContentType, Hash, Bytes, UpdatedAtUtc)`, and returns the updated avatar URL (`api/users/current/profile/avatar?v={hash}`) and `HasCustomAvatar = true`. Returns `SharedProblemDetails` (400 / 413) on validation failure.
   - `DELETE api/users/current/profile/avatar` (`[EndpointAuthorize(Policy = PermissionIds.ProfileWrite)]`): removes any stored custom avatar for the current principal and returns the fallback `TimeWarp.Multiavatar` data URI and `HasCustomAvatar = false`.
   - `GET api/users/current/profile/avatar` (`[EndpointAuthorize(Policy = PermissionIds.ProfileRead)]`): streams the current user's stored avatar bytes with canonical `Content-Type`, `X-Content-Type-Options: nosniff`, and `Cache-Control: private, max-age=31536000, immutable` when `?v=` matches the stored hash (otherwise `private, no-cache`), or `404` when no custom avatar exists.
2. Update `GetProfile.Response` and `GetProfile.Handler`:
   - Add `bool HasCustomAvatar` to `GetProfile.Response` (preserve it alongside `Avatar` in `ProfileState.UpdateProfile` so editing DisplayName/Preferences never clears the custom avatar state).
   - When a custom avatar exists for the signed-in principal, return `Avatar = $"api/users/current/profile/avatar?v={hash}"` and `HasCustomAvatar = true`; otherwise keep the existing `TimeWarp.Multiavatar` SVG data URI and `HasCustomAvatar = false`.
3. Add `IProfileAvatarStore` with separate metadata lookup (`GetHashAsync` / `GetAsync` / `SaveAsync` / `DeleteAsync`) so normal `GetProfile` queries do not load image `bytea` payloads:
   - **Default / non-Postgres:** `InMemoryProfileAvatarStore` (`ConcurrentDictionary<ProfileId, StoredProfileAvatar>`) registered by `InMemoryProfileStoresModule` so custom avatars work even when `postgres` is disabled or unconfigured.
   - **`#if postgres`:** `EfProfileAvatarStore` backed by a dedicated `profiles.profile_avatars` table (`ProfileId` PK/FK with cascade delete, `ContentType`, `Hash`, `Bytes` `bytea`, `UpdatedAtUtc`) + EF Core migration and `PostgresDbModule` registration. Preserve `#if postgres` regions cleanly (`TWA0008` / `TWA0010`).
4. Run `dev regenerate-generated` if any `[ApiRoute]` prefixes change and commit any regenerated files (`goldens/ingress/WebServerApiRoutePrefixes.g.cs`).

### 3. Blazor WASM State & `/Profile` UI

1. Add `UploadProfileAvatar` and `DeleteProfileAvatar` actions to `ProfileState` (following `tw-blazor` action dispatch conventions — component handlers only dispatch state actions). Both actions update `ProfileState.ProfileResponse` (`Avatar` and `HasCustomAvatar`) immediately on success so `ProfilePage`, `HomePage`, `Profile.razor`, and `ShellUserCard` (task 577) all reflect the new or reset avatar without reloading.
2. Update `source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor` (and its `.razor.css` per `tw-blazor-css-strategy`, no `<style>` tags):
   - Beside the `<FluentAvatar>`, provide:
     - **Upload avatar** via `<FluentInputFile Mode="InputFileMode.Buffer" Accept=".png,.jpg,.jpeg,.webp" ... />` that validates the selected bytes on the client with the shared `ProfileAvatarValidator` before dispatching the upload action, and displays inline validation or server error messages clearly.
     - **Reset to default** button shown when `ProfileState.ProfileResponse?.HasCustomAvatar == true`.
     - Compact visible requirements summary derived from `ProfileAvatarRules` (format, `1:1` square, `128–512 px`, `256 KB` max).
     - **Copy prompt for AI** button (copies `ProfileAvatarRules.BuildAgentPrompt()` via clipboard interop with "Copied" feedback) plus an expandable disclosure (`<details>` or toggle) showing the exact prompt text so users can inspect or manually copy it if clipboard permissions are blocked.
   - Keep `FormPrefillScope` / `EditForm` dirty tracking clean (uploading/resetting an avatar is an immediate action independent of unsaved profile form edits).

### 4. Tests & Gates

1. Unit tests for `ProfileAvatarValidator` and `ProfileAvatarRules.BuildAgentPrompt()`:
   - Valid PNG, JPEG (baseline & progressive), and WebP (`VP8`, `VP8L`, `VP8X`) at boundary dimensions (`128×128`, `512×512`) and boundary byte sizes (`<= 256 KiB`).
   - Rejected cases: empty, `> 256 KiB`, SVG, GIF, arbitrary bytes, spoofed extension/MIME, truncated/corrupt headers, non-square (`256×128`), too small (`64×64`), too large (`1024×1024`).
   - Prompt output contains every live constant from `ProfileAvatarRules` and explicitly instructs stripping EXIF/metadata.
2. Handler / server integration tests for `PUT`, `GET`, and `DELETE` avatar endpoints (authz, `X-Content-Type-Options: nosniff`, cache headers, `404` when absent, `400`/`413` on invalid uploads, `GetProfile` returning the `?v={hash}` URL vs Multiavatar default).
3. Postgres persistence test (`tests/container-apps/web/web-infrastructure-tests/profile-postgres-persistence-tests.cs`) verifying `EfProfileAvatarStore` round-trip and delete.
4. UI / Playwright test verifying client-side rejection of an invalid file, successful upload updating both `/Profile` and the sidebar `ShellUserCard` (task 577), copying/viewing the AI prompt, and resetting back to the Multiavatar default.
5. Verify `./bin/dev build` (0 warnings, 0 errors), `dev regenerate-generated` diff cleanliness, and `dev template-smoke --matrix` (because `#if postgres` paths are touched).

## Checklist

- [x] Implement `ProfileAvatarRules`, pure-C# `ProfileAvatarValidator`, and `BuildAgentPrompt()` in `web-contracts`
- [x] Add `IProfileAvatarStore`, `InMemoryProfileAvatarStore`, and `#if postgres` `EfProfileAvatarStore` + EF migration
- [x] Add `PUT`, `GET`, and `DELETE` `api/users/current/profile/avatar` endpoints and update `GetProfile`
- [x] Add `ProfileState` upload/delete actions and preserve `HasCustomAvatar` on `UpdateProfile`
- [x] Add upload, reset-to-default, client validation, and copyable/expandable AI prompt UI to `ProfilePage.razor`
- [x] Add unit, integration, Postgres persistence, and UI/Playwright tests
- [x] Run `dev regenerate-generated`, `./bin/dev build`, targeted tests, and `dev template-smoke --matrix`
- [x] Record `## Results` and `### How to validate`

## Results

A signed-in person can replace the generated profile picture with a square PNG, JPEG, or WebP of at most 256 KiB, and can put the generated picture back. One pure C# checker in the profile contracts decides for the browser and the server, and the copyable prompt on `/Profile` is built from those same constants, including the instruction to strip EXIF, camera, and GPS data. The bytes live in a separate store (in memory, or `profiles.profile_avatars` when Postgres is on) so a profile read does not load the image. Put, get, and delete sit on `api/users/current/profile/avatar`. The upload accept list leaves out `application/json` so the OpenAPI document stays a binary body, and `AcceptsMetadata` is fully qualified so the endpoint compiles when the postgres template flag is off. The picture controls have their own "Profile picture" heading above the profile form. Every refusal message, the requirements line, and the prompt build the size ("256 KB") and the format list ("PNG, JPEG, or WebP") from the rule constants, so changing a limit changes every message. The avatar runfile no longer suppresses analyzers. Its test classes stay internal, the stub principal constructor uses a block body, and `PrincipalId.From` uses `var` where the type is apparent. The other ids on the old `NoWarn` line do not fire on this file.

Screenshot: [evidence/profile-page.png](evidence/profile-page.png) route `/Profile` principal new passkey Member look at the "Profile picture" heading, the uploaded orange avatar, the requirements, Reset to default, the expanded prompt, and the shell user card. Earlier capture: [evidence/profile.png](evidence/profile.png).

### How to validate

Smoke: Sign in and open `/Profile`. Expect the requirements line "PNG, JPEG, or WebP. Square (1:1), 128–512 px, 256 KB max.", Upload avatar, and Copy prompt for AI, with no Reset button yet. Choose a square PNG from 128 to 512 pixels. Expect that picture on the page and in the shell user card, and expect Reset to default. Expand Avatar prompt and expect the sentence that says to strip EXIF, camera, and GPS metadata. Reset to default and expect the generated picture back, with Reset gone. Choose a GIF named `.png` and expect an inline message that names GIF and no custom picture.

Expect: `./bin/dev build` is 0 warnings and 0 errors. The avatar checker, the three avatar endpoints, the Postgres store, the profile state update, and the Playwright page flow pass. `./bin/dev template-smoke --matrix` passes, including the no-postgres app.

- `./bin/dev build` — PASS, 0 warnings, 0 errors, 107.7s
- `./bin/dev test source/container-apps/web/features/profile/profile-avatar-tests.cs` — PASS, 10.8s. Standalone runfile (`#if !JARIBU_MULTI`).
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/open-api-binary-content-tests.cs` — PASS, 12.0s. Not a standalone runfile; CI runs it.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/profile/profile-avatar-endpoint-tests.cs` — PASS, 10.6s. Not a standalone runfile; CI runs it.
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/profile-postgres-persistence-tests.cs` — PASS, 18.9s. Not a standalone runfile; CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/profile-avatar-playwright-tests.cs` — PASS, 27.3s. Not a standalone runfile; CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/profiles/profile-state-tests.cs` — PASS, 10.1s. Not a standalone runfile; CI runs it.
- `./bin/dev test source/container-apps/web/features/profile/get-profile/get-profile-tests.cs` — PASS, 10.0s. Standalone runfile (`#if !JARIBU_MULTI`).
- `./bin/dev regenerate-generated` — exit 0. No diff in `goldens/ingress` or the feature-filename grammar outputs.
- `./bin/dev template-smoke --matrix` — SUCCEEDED in 1682.6s. SmokeDefault, SmokeNoPostgres, SmokeNoApi, SmokeNoWeb, SmokeNoGrpc, SmokeNoYarp, and SmokeWebOnly each OK.
- `./bin/dev deps check` — not run. No package reference changed.

Fix pass for review round 1 (M1, M2, M3):

- `./bin/dev build` — PASS, 0 warnings, 0 errors, 114.9s
- `./bin/dev test source/container-apps/web/features/profile/profile-avatar-tests.cs` — PASS, 10.2s. Standalone runfile.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/profile/profile-avatar-endpoint-tests.cs` — PASS, 11.2s, 5 tests (new: 403 without profile permissions on PUT, GET, and DELETE; 413 problem+json for a body four times MaxBytes). Not a standalone runfile; CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/profile-avatar-playwright-tests.cs` — PASS, 30.1s (page avatar src checked after upload and after reset). Not a standalone runfile; CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/profiles/profile-page-prefill-tests.cs` — PASS, 10.2s (covers the edited `ProfilePage.razor`). Not a standalone runfile; CI runs it.
- `regenerate-generated` and `template-smoke --matrix` — not rerun. No route, grammar, or `#if` region changed in this pass.

Audit fix pass (analyzer suppressions on `profile-avatar-tests.cs`):

- `./bin/dev build` — PASS, 0 warnings, 0 errors, 117.2s
- `./bin/dev test source/container-apps/web/features/profile/profile-avatar-tests.cs` — PASS, 10.2s. Standalone runfile (`#if !JARIBU_MULTI`).

### Review

- Round 1 (effort 3, roster: general): 0 bugs, 3 suggestions open (M1 avatar block has no heading
  and sits between two "Profile" headings, M2 refusal text hard-codes "256 KB" and the format list,
  M3 no 403, Kestrel-413, or page-avatar-src tests), 2 nits wontfix (M4, M5). Disposition pending
  a fix pass for M1, M2, and M3. Paths: `review/review-framework.md`, `review/round-1/general.md`,
  `review/round-1/merged.md`.
- Fix pass (implement-fix-2): M1 fixed (own "Profile picture" FormSection, screenshot retaken),
  M2 fixed (`SizeLimitPhrase`, `AllowedFormats`, and `AllowedFormatsPhrase` feed every detail, the
  summary, and the prompt; tests assert the computed text), M3 fixed (403 test, Kestrel-size 413
  test, page avatar src assertions).
- Round 2 (effort 2, roster: general): re-verified M1, M2, and M3 as fixed on f324b6036 and the
  retaken screenshot; no new findings. Final counts: bug 0; suggestion 3 fixed; nit 2 wontfix
  (M4, M5); 0 open.
- **Disposition: accepted-exceptions** (M4 duplicate client check matches the `FeedbackListPage`
  pattern; M5 "Copied" label is cosmetic). Paths: `review/review-framework.md`,
  `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Session

- Created: 1123657 (2026-12-06)
- Implementation: task-work implementer (2026-12-10)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25da5-bd1c-7b03-b173-696f2085763d, max-turns 500, Done — 2026-12-10T03:56:14Z
- Evidence: captured evidence/profile-page.png with playwright-cli from `aspire start --isolated` (the default Aspire ports were already held), signed in with a new passkey (display name Member), uploaded a square PNG (2026-12-10)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25e18-3459-7072-82cb-500348255d5e, max-turns 500, Done — 2026-12-10T04:06:20Z
- Review oracle round 1: Claude Code (claude-opus-5-5), body tw-implementation-review, effort 3, roster general, max-turns 200; 3 suggestions open, fix pass requested (2026-12-10)
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ddb2c3b9-6e4b-4a2f-9316-54ce27b628a5, max-turns 200, artifacts general.md, merged.md — 2026-12-10T04:09:38Z

- Fix pass for review round 1: implementer-claude (claude-opus-5-5), M1, M2, M3 fixed; evidence/profile-page.png retaken from the in-memory Playwright host (same sign-in and upload as the Playwright test, temporary screenshot line not committed) (2026-12-10)
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 4c85e0e4-4314-4b9d-89a8-27832237ffa4, max-turns 500, Done — 2026-12-10T04:17:20Z
- Review oracle round 2: Claude Code (claude-opus-5-5), body tw-implementation-review, effort 2, roster general, max-turns 120; 0 open, disposition accepted-exceptions (2026-12-10)
- Audit fix: removed the `NoWarn` preamble on `profile-avatar-tests.cs`. IDE0021 is a block-body constructor; IDE0007 is `var` on `PrincipalId.From`. The other listed ids do not fire (2026-12-10)

## Review

- Round 1: Blocked — open M1, M2, M3
- Fix pass: M1, M2, M3 fixed
- Round 2: Done
## Notes

- Reference patterns already in the repo:
  - Shared upload rules & magic-byte validation: `source/container-apps/web/features/feedback/feedback-attachment-rules-contracts.cs` and `feedback-attachment-content-application.cs`
  - Raw binary upload/download FastEndpoints: `source/container-apps/web/features/feedback/upload-feedback-attachment/upload-feedback-attachment-endpoint-server.cs` and `download-feedback-attachment/download-feedback-attachment-endpoint-server.cs`
  - Client `FluentInputFile` buffer upload: `source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor`
  - Profile aggregate, stores, and state: `source/container-apps/web/features/profile/`, `source/container-apps/web/platform/postgres/postgres-db-module-server.cs`, `source/container-apps/web/projects/web-spa/features/profiles/`
- Per Steven (2026-12-07): no standalone repo/global skill is needed; strict rejection on invalid uploads (no server-side resize/re-encode), and the in-app copyable AI prompt tells the user/agent to strip metadata (EXIF/GPS).
