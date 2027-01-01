# Check At Build Time That Page Sections Sit In Cards

## Description

Task 720 put every page section in a card and wrote the rule in the "Forms" section of
`skills/tw-blazor/SKILL.md`. Nothing enforces it, so a new page can break it again without anyone
noticing. Steven asked on 2026-12-30 whether this consistency can be enforced, and wanted the pages
fixed first. They are.

Add a check that fails with a message that names the fix.

## Requirements

- The check reports:
  - section content of a routed page outside a `Card` or `Section`
  - a shared card inside another shared card
  - `FormActions` inside a `FormSection`
  - a submit or save button outside `FormActions`, or outside the card of its form
- It follows child content through `EditForm`, `FormPrefillScope`, authorization views and
  conditionals. A scan of tags alone is not enough: it misses the Design System samples that render
  dynamically and misreports Todo Item, whose card comes from `FormContainer`.
- These pass without an exception: the role pages, both principal editors and the three feedback text
  areas.
- These are allowed: the main wrapper and column gap of `FormContainer`, the catalogue and usage
  panel on `/DesignSystem`, page introductions such as New Role, the `IntegrationCard` status banner
  on `/Admin/AI`, and inline controls (Profile picture, Setup checklist items, Footer links row
  commands, the status selector in Feedback admin).
- Prefer a Roslyn analyzer beside `TWA0052` (`form-field-checkbox-analyzer.cs`). Where an analyzer
  cannot see the structure, use a render test like `DesignSystemCatalog_Should_`. Record the choice in
  the Design region.
- Generated apps get the check too, so its messages use no TimeWarp page names.
- The skill text says the rule is checked, and by what.

## Checklist

- [ ] Check written, with a passing and a failing case for each reported form
- [ ] Every page in this repository passes, without blanket exceptions
- [ ] Skill text updated

## Out of scope

- Changing the rule or the look of a page. Fix a page only where the check finds a real break.

## Notes

- The source of these requirements is "Page inventory and later build check" in the `work.md` of
  task 720. It also describes a browser check of spacing, which is not part of this task.

## Propagation

required

## Session

- Created: from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058 (2027-01-01)
