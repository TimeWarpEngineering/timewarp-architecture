# Add show-hide eye toggle to the chat-target API key field

## Description

The API key input in `ChatTargetEditor.razor`
(`source/container-apps/web/projects/web-spa/components/composites/`) is a password input with
no way to see what was pasted. Add an eye icon button at the end of the input that toggles the
key between masked and visible. Admin → AI and Profile both use this component, so both get it.

## Requirements

- An eye icon button sits inside the API key `FluentTextInput` (its end slot), not beside it.
- Masked is the default. Clicking switches `TextInputType` between `Password` and `Text`, and
  the icon between Eye and EyeOff (FluentUI v5 icons; check the fluent-ui-blazor MCP for the
  end-slot and icon API).
- The toggle state is local UI state in the component. It is not a parameter and not in
  TimeWarp.State.
- The button is `Type="ButtonType.Button"` so it never submits the form, has an `aria-label`
  that says what a click does ("Show API key" / "Hide API key"), `aria-pressed`, and a
  `data-qa` of `QaPrefix + "ApiKeyToggle"`.
- `Disabled` disables the toggle with the input.
- The field returns to masked when the key value is cleared by the parent (after a save).
- `AutoComplete="new-password"` and the hint text stay as they are.
- Styling follows `tw-blazor-css-strategy` (isolated CSS in `ChatTargetEditor.razor.css`, no
  `<style>` element).

## Goal (implementer restatement)

Let a person see the API key they pasted in the shared chat-target editor (Admin → AI and
Profile) before saving it. An eye button inside the API key input's end slot switches the
input between masked and plain text.

Done when:

- The button is inside the input (EndTemplate), the field starts masked, and each click flips
  the input type (Password/Text) and the icon (Eye/EyeOff).
- The visible flag is local component state only.
- The button never submits the form (`ButtonType.Button`), its `aria-label` says what a click
  does, it carries `aria-pressed`, and its `data-qa` is `QaPrefix + "ApiKeyToggle"`.
- `Disabled` disables the button too, and the field re-masks when the parent clears the key.
- `AutoComplete="new-password"` and the hint text are unchanged; styling stays in isolated CSS.
- A test clicks the button and sees the input type and label change; the component's Design
  comment describes the toggle.

## Checklist

- [x] Eye toggle in the API key input's end slot, masked by default
- [x] Accessible name, `aria-pressed`, `data-qa`
- [x] Re-masks when the key is cleared; disabled with the input
- [x] Test covers toggle: input type and label change on click (Jaribu, in `web-spa-integration-tests` beside the existing editor tests, plus the Playwright editor test)
- [x] Purpose/Design comment in the component updated
- [x] `dev build` 0 warnings; `dev check-version` passes with no bump (source 2.0.0-beta.38 is ahead of NuGet 2.0.0-beta.37). `dev template-smoke` was not run locally; it is the PR CI gate and runs there.

## Session

- Created: 9476121f-9da6-43d1-bc07-599c373ae06e (2026-12-13)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 27fa1ecd-039b-4a9d-adb5-7956bc6b717d, max-turns 500, Done — 2026-12-13T13:54:19Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session d0ee96b8-ec20-41dd-8225-d873e742d06b, max-turns 500, Done — 2026-12-13T13:54:54Z
- Review oracle: grok, effort 2, roster general, round 1, disposition clean (2026-12-13). Harness did not expose a reviewer session id.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a26faf-73d5-71b1-8c8d-607767d9c11e, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-13T14:02:07Z
- Installed ganda changed during this walk: was 12288 bytes f5eb4e074598a8fe47eac230f1db82f1d05d7e7d1276384eea7fd1f75a9d6c8e; now 12288 bytes b82c166a94f90dbfb15961fc24378f13cb8c3648b17c6471bc2d06f56a2215df

## Review

- Round 1: Done

## Notes

Request: Steven 2026-12-13, screenshot of the masked API key field, "add the eye ball icon to
toggle visibility".

## Results

The API key field in the shared chat-target editor (Admin → AI and Profile) now has an eye
button inside the input's end slot. The field starts masked. Each click switches the input
between `Password` and `Text` and the icon between Eye and EyeOff. The flag is local state in
`ChatTargetEditor` and is not a parameter or TimeWarp.State. The button is `ButtonType.Button`,
so it never submits the form. Its `aria-label` says what a click does ("Show API key" / "Hide
API key"), it sets `aria-pressed`, its `data-qa` is `QaPrefix + "ApiKeyToggle"`, and `Disabled`
covers it. When the parent changes the key to empty (a save clears the command), the field
masks again. Deleting the text yourself keeps the view you chose. `ControlStyle` uses
`FluentTextInput.HidePasswordToggle`, so Edge does not add its own second reveal eye.
`AutoComplete="new-password"` and the hint text are unchanged. No CSS was needed, because
FluentUI lays out the end slot.

Tests: the new `chat-target-editor-key-toggle-tests.cs` renders the editor on the shared
`ClickRenderer` and fires the real button click. It covers the default mask, show then hide,
re-mask after a parent clear, and Disabled. `ClickRenderer` (in
`notification-copy-test-doubles.cs`) now also records each element's attributes by `data-qa`
and every attribute a diff sets, so the tests can read the input's `type` and `aria-pressed`.
The Playwright editor test now types a fake key on both pages. It checks the shadow input's
`type` property and the button's labels before and after a click, and writes the screenshots.

Evidence ([readme](evidence/readme.md)):
[chat-target-editor.png](evidence/chat-target-editor.png) (the shared component, captured on /Admin/AI),
[admin-ai.png](evidence/admin-ai.png),
[admin-ai-key-shown.png](evidence/admin-ai-key-shown.png),
[profile.png](evidence/profile.png),
[profile-key-shown.png](evidence/profile-key-shown.png).

Gates (final tree):

- `./bin/dev build`: PASS, 0 errors, 0 warnings
- `./bin/dev test` with the files below, in one call: PASS, 5 classes, 0 failed
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/ai/chat-target-editor-key-toggle-tests.cs`: 4/4 passed (new; csproj test file, not a standalone runfile; CI runs the suite)
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/ai/chat-target-editor-tests.cs`: 3/3 passed (covers the edited component)
  - `tests/container-apps/web/web-spa-integration-tests/features/notification/notification-copy-tests.cs`: 7/7 passed (uses the edited `ClickRenderer`)
  - `tests/container-apps/web/web-spa-integration-tests/features/application/assembly-info-copy-tests.cs`: 7/7 passed (uses the edited `ClickRenderer`)
  - `tests/container-apps/web/web-spa-playwright-tests/chat-target-editor-playwright-tests.cs`: 1/1 passed (edited)
- `./bin/dev check-version`: PASS, no bump needed
- `./bin/dev deps check`: not run, because no package reference changed
- `dev template-smoke`: not run locally; the PR CI gate runs it

### Review

Round 1, effort 2, roster general. Counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. Disposition: clean. No wontfix and no escalation. The implementer restatement matches the original task, so there is no misread under Learnings.

Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

### How to validate

Smoke: `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/ai/chat-target-editor-key-toggle-tests.cs tests/container-apps/web/web-spa-playwright-tests/chat-target-editor-playwright-tests.cs`.
Expect: both pass. The Playwright run writes `admin-ai*.png` and `profile*.png` under the test
project's `playwright-screenshots/ChatTargetEditor_Given_Wasm/` folder.

Manual: `./bin/dev run`, sign in, open `/Admin/AI` and `/Profile`, and paste a key into API key.
Expect: dots, plus an eye at the right end of the field. Click the eye: the key shows and the icon
becomes EyeOff. Click again: masked. Tab to the button and press Enter: the field toggles and the
form is not submitted. Save the chat target: the cleared field is masked again.

