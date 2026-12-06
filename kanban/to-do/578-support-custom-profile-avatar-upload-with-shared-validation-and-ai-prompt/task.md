# Support custom profile avatar upload with shared validation and AI prompt

## Description

Allow a signed-in user on `/Profile` to replace the default deterministic `TimeWarp.Multiavatar` avatar with a user-provided image (and reset back to the default), enforce identical strict validation rules on both the Blazor WASM client and the server from one shared contract definition, and provide a copyable AI prompt on `/Profile` built directly from those rule constants so users can hand the exact requirements to an agent or image generator without drift. No standalone agent skill is required.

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

- [ ] Implement `ProfileAvatarRules`, pure-C# `ProfileAvatarValidator`, and `BuildAgentPrompt()` in `web-contracts`
- [ ] Add `IProfileAvatarStore`, `InMemoryProfileAvatarStore`, and `#if postgres` `EfProfileAvatarStore` + EF migration
- [ ] Add `PUT`, `GET`, and `DELETE` `api/users/current/profile/avatar` endpoints and update `GetProfile`
- [ ] Add `ProfileState` upload/delete actions and preserve `HasCustomAvatar` on `UpdateProfile`
- [ ] Add upload, reset-to-default, client validation, and copyable/expandable AI prompt UI to `ProfilePage.razor`
- [ ] Add unit, integration, Postgres persistence, and UI/Playwright tests
- [ ] Run `dev regenerate-generated`, `./bin/dev build`, targeted tests, and `dev template-smoke --matrix`
- [ ] Record `## Results` and `### How to validate`

## Session

- Created: 1123657 (2026-12-06)

## Notes

- Reference patterns already in the repo:
  - Shared upload rules & magic-byte validation: `source/container-apps/web/features/feedback/feedback-attachment-rules-contracts.cs` and `feedback-attachment-content-application.cs`
  - Raw binary upload/download FastEndpoints: `source/container-apps/web/features/feedback/upload-feedback-attachment/upload-feedback-attachment-endpoint-server.cs` and `download-feedback-attachment/download-feedback-attachment-endpoint-server.cs`
  - Client `FluentInputFile` buffer upload: `source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor`
  - Profile aggregate, stores, and state: `source/container-apps/web/features/profile/`, `source/container-apps/web/platform/postgres/postgres-db-module-server.cs`, `source/container-apps/web/projects/web-spa/features/profiles/`
- Per Steven (2026-12-07): no standalone repo/global skill is needed; strict rejection on invalid uploads (no server-side resize/re-encode), and the in-app copyable AI prompt tells the user/agent to strip metadata (EXIF/GPS).
