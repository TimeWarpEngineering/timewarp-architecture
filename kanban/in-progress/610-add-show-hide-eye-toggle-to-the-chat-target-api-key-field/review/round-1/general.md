# Round 1 — general
**Date:** 2026-12-13
**Scope reviewed:** branch `task/610-add-show-hide-eye-toggle-to-the-chat-target-api` vs `master`, plus evidence screenshots listed in `task.md` `## Results`.

## Summary

The shared `ChatTargetEditor` API key field now has an eye button in `FluentTextInput.EndTemplate`. It starts as `TextInputType.Password` with the Eye icon and the label "Show API key". A click flips local `ApiKeyVisible`, the input type, the icon (Eye / EyeOff), `aria-pressed`, and the label. `ButtonType.Button` keeps it from submitting the Admin and Profile forms. `Disabled` is passed through. `OnParametersSet` re-masks only when the parent changes `ApiKey` to empty, which both save handlers do (`Command.ApiKey = ""` and `KeyCommand.ApiKey = ""`). Typing a clear sets `SyncedApiKey` in `SetApiKeyAsync`, so a person who deletes the text keeps the view they chose. That matches the task, which asks for a remask when the parent clears the key after a save.

The implementer restatement matches the original requirements. No misread. `AutoComplete="new-password"` and the hint text are unchanged. There is no `<style>` element and no new CSS; FluentUI places the end slot, and the screenshots show the button inside the field. `ControlStyle` is `FluentTextInput.HidePasswordToggle`, which the FluentUI 5.1.0 docs describe as the CSS that hides the browser password reveal, applied on first render. The value does not change later, so that limit does not drop the rule.

Recorded gates cover the change: `./bin/dev build` 0 warnings, the new toggle class (4), the existing editor class (3), the two suites that share `ClickRenderer` (7 and 7), and the Playwright editor test (1). `dev check-version` passed with no bump. `dev template-smoke` is left to PR CI, which matches the checklist. Gates were not re-run here.

The five evidence shots show the eye inside the API key field on Admin → AI and Profile, masked and shown. Section title "Chat target" matches the form. Hint copy is the required unchanged sentence and still describes the post-save behavior.

## Issues

None.
