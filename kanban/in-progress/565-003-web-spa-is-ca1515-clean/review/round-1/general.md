# Round 1 — general
**Date:** 2026-12-03
**Scope reviewed:** branch against `4758a6f0c`, excluding `kanban/` (112 files). Also the kitchen record: `## Results`, `### How to validate`, `## Notes`, and `evidence/`.

## Summary

The change does what the task asks in one direction. 133 public types became internal, the project `NoWarn` for CA1515 is gone, the `**/*.razor.cs` opt-out is narrow and names its reason, and the `features/**/*state*.cs` glob is tied to a stated mechanism (the public `StateJsonContext`). The change also goes the other way, and the task did not ask for that. About 25 types, plus members on public states and components, went from `internal` to `public` because test assemblies name them. Those test assemblies are already `InternalsVisibleTo` friends of web-spa (`web-spa.csproj:120-124`), so the widening was not needed. Each widened type then got its own CA1515 opt-out, `DesignSystemPartLookup.Url` got a CA1055 suppression, and the shared StateAccess generator now emits a public `BaseHandler`. The opt-out comments also mostly give generic either/or reasons, not a named mechanism.

Recorded gates are complete for the change as written: build 0 warnings, the generator test class, web-spa-integration-tests (728 passed), template-smoke, and audit. `2.0.0-beta.36` is not released yet (the latest remote tag is `v2.0.0-beta.34`), so the generator emit change ships in the same release as the template's public `BaseHandler` and does not break generated apps that use the Generators package. The fix for Issue 1 reverts that change anyway.

## Issues

### Issue 1 — Severity: bug
- File: source/container-apps/web/projects/web-spa/features/base/base-handler.cs:19 (and the files listed below)
- Description: The change makes internal types and members public, then suppresses CA1515 on them. That runs against the task's goal ("if a class has no consumer shouldn't it be internal?"). The task's rule is that a type *stays* public when another assembly uses it. It does not say to make an internal type public. Every widened type was already used by tests through the existing friend assemblies (`web-spa-integration-tests`, `web-spa-playwright-tests`, `web-server-integration-tests`, `api-server-integration-tests`, `timewarp-testing`), and master built with them internal. For example, `tests/.../filter-bar-render-tests.cs:109` constructs `SearchDebouncer`, which was internal on master. web-server does not reference any of them: the `PolicyRegistration` hit in web-server is `PermissionPolicyRegistration`. The Notes explain the method: friends were removed, every type the compiler named was made public, then the friends were put back. The widenings stayed after the friends returned.

  Types widened from internal to public: `SearchDebouncer`, `RovingSelection` (with `MoveResult`, `HandledKeys`, `CancelScript`), `BrandOptionsValidator`, `RelayChatClient`, `NavigationPromptGate`, `PolicyRegistration`, `BaseHandler`, `ApiHandler`, `DefaultApiHandler`, `DesignSystemPartLookup`, `DesignSystemParts` (with `Group`, `SelectionKind`, `Part`, `Selection`, `PageOrder`), `PasskeyCeremonyKind`, `PasskeyCeremonyFailureReporting` (and its constants), `ClipboardJsModule`, `ScreenshotJsModule` (with `BrowserCapture`), `SignOutJsModule`, `WebAuthnJsModule` (with `BrowserCeremonyResult`), `IConfirmationService`, and the nested `Handler` classes in `xai-api-key-state.clear-xai-api-key.cs` (with its `Confirm*` constants), `form-draft-state.clear-drafts.cs`, `form-draft-state.save-draft.cs`, `form-draft-state.session-changed.cs`, `unsaved-changes-state.open-leave-prompt.cs`, and `profile-state.sign-out.cs`.

  Members widened from internal to public: `XaiApiKeyState.Apply`, `ApplicationState.Initialize`, `WeatherForecastsState.Initialize`, `NotificationState.AddMessage`, `FilterBar.OnSearchChanged`, `FilterBar.OnSearchKeyDown`, and `LoginPage.GetSafeReturnUrl`.

  Knock-on effects:
  - About 17 new `.editorconfig` CA1515 sections cover only widened types.
  - `.timewarp/suppression-baseline.json` CA1515 count goes from 29 to 176.
  - A CA1055 `[SuppressMessage]` on `DesignSystemPartLookup.Url` (`design-system-part-lookup.cs:43`) is needed only because the type is now externally visible. That silences a check the widening caused.
  - The shared generator change (`state-access-source-generator.cs:83-85`) and its test expectation (`state-access-source-generator-tests.cs:66`).
  - The `base-handler.cs` Design note says integration tests naming `ApiHandler` forces public. That is false while `InternalsVisibleTo` friends exist.

  `## Results` says "133 … are now internal. The other 406 stay public" and does not mention the types that became public.
- Suggestion:
  - Revert every internal-to-public flip listed above, including the member widenings.
  - Remove the `.editorconfig` sections that only covered those types.
  - Remove the CA1055 suppression.
  - Revert the generator emit, its test, and the `base-handler.cs` Design note. `ApiHandler.Publisher` can go back to a protected readonly field, or stay a property.
  - Rebaseline the suppression count.
  - Correct the bucket table and `## Results` so they state what moved in each direction.
- Status: open

### Issue 2 — Severity: suggestion
- File: .editorconfig:734 (90 sections), plus the 10 sections that read "public StateJsonContext or a public component exposes it" and the "required public (0122: …)" sections at .editorconfig:598-610
- Description: The task's rules say to "Name the framework and the mechanism" and to use "the narrowest opt-out that covers the group … with a one-line reason, not one suppression per type". 90 per-file sections share one either/or comment: "web-server or a web-spa test project names a type here, or a public member exposes it". A reader cannot tell from it which assembly or which public member keeps the type public, so a later pass cannot check whether the reason still holds. "0122" is a bare compiler code (CS0122) with no explanation. Several sections are one per file for one mechanism. For example, the `features/application/agent/*` files kept public by the agent tests could be one group with one named reason.
- Suggestion: After Issue 1 is fixed, have each remaining section, or group of sections, name its consumer: the test project and type, the web-server file, or the public member that exposes it. Merge sections that share a mechanism under one comment. Spell out CS0122.
- Status: open

### Issue 3 — Severity: nit
- File: .editorconfig:660-715
- Description: Runs of blank lines (up to 12 in a row) are left among the "public StateJsonContext or a public component exposes it" sections, apparently where sections were deleted.
- Suggestion: Collapse each run to one blank line.
- Status: open

## Observations (not findings)

- The bucket "Tests construct the action — 194" keeps 97 action types and 97 action-set types public because tests construct them. That follows the task's rule ("A type another assembly uses stays public"), so this review does not raise it. The friend assemblies that make Issue 1 unnecessary would let these be internal too. If Steven wants that, the `features/**/*state*.cs` glob could shrink to the JSON-serialized types alone. That is a spec decision, not an implementation defect.
- `.razor` files with no code-behind do not report CA1515. The Notes record this, and it matches what the task asked to check.
