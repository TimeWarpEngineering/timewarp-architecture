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

## Checklist

- [ ] Eye toggle in the API key input's end slot, masked by default
- [ ] Accessible name, `aria-pressed`, `data-qa`
- [ ] Re-masks when the key is cleared; disabled with the input
- [ ] Test covers toggle: input type and label change on click (co-located Jaribu runfile)
- [ ] Purpose/Design comment in the component updated
- [ ] `dev build` 0 warnings; `dev template-smoke`; version bump if `dev check-version` asks

## Session

- Created: 9476121f-9da6-43d1-bc07-599c373ae06e (2026-12-13)

## Notes

Request: Steven 2026-12-13, screenshot of the masked API key field, "add the eye ball icon to
toggle visibility".
