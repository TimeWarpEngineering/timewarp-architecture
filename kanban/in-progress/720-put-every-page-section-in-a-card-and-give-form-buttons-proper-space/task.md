# Put every page section in a card and give form buttons proper space

## Description

Pages of the web app do not agree on how a section looks. Most put each section in a card.
A few separate sections with a divider line, and some do both. Nothing written says which to
use. On the pages with dividers, a form's buttons touch the line and sit right above the next
section's heading. Steven saw it on 2026-12-30 comparing `/Admin/AI` with
`/admin/microsoft-365`, and approved the rule below.

## The rule

1. Every section of a page sits in a card (`Section`, or `Card` where a page needs no loading
   state or policy).
2. A divider is used only inside a card, between the parts of the same form (`FormSection`).
   The last part of a form draws no line of its own under its fields unless buttons follow it.
3. A form's buttons (`FormActions`) are inside that form's card, after the fields they save.
4. The shared components own the space around dividers and buttons. A page adds none itself.

## Propagation

required

## Requirements

### Shared components

- Fix the button spacing in `FormSection` / `FormActions`, not in a page. Today
  `FormSection:last-of-type` removes the bottom margin, `FormActions` has no margin, and the
  section's bottom padding is above the line, so nothing separates the line from the buttons.
  Card 234 review round 1 (M2 and M3) explains how it got that way. The line above the buttons
  stays; the missing space is the fault.
- `FormContainer` keeps its present spacing. Check that the fix does not add a second gap there.
- Correct the Design regions of the components that describe the old spacing.

### Pages that break the rule

Paths are under `source/container-apps/web/projects/web-spa/features/`.

| Page | Today |
|---|---|
| `/Admin/AI` (`admin/ai/pages/AiPage.razor`) | dividers, no cards |
| `/Admin/Authentication` (`admin/site-settings/pages/AuthenticationPage.razor`) | dividers, no cards |
| `/Admin/FooterLinks` (`admin/site-settings/pages/FooterLinksPage.razor`) | no card, only lines between rows |
| `/Profile` (`profiles/pages/ProfilePage.razor`) | cards, except "Chat target" |

- On `/Admin/AI`, "Answer scope" puts its buttons inside its `FormSection`, unlike the rest of
  the page. Make it the same as the others.
- A bordered row such as "Chat API … Configured" may stay inside a card if it still reads well.
  Avoid a card that looks like a second card around it.
- `/Admin/Setup` draws its cards with its own CSS. Use the shared `Card` unless a reason
  against it is found, and record that reason in its Design region.
- Check the pages that already have dividers inside a card for the same button fault: New role,
  Role detail, Profile and the form on `/Feedback`.
- Go through the remaining pages once against the rule. Fix a small break; list anything larger
  in `work.md`.

### What must not change

- What the pages do: fields, validation, saving, permissions, loading and error states, and
  the `data-qa` attributes the tests use.

### Written down

- State the rule once, in the `tw-blazor` skill of this repository, beside its text on `Section`
  and the form components. The Purpose and Design regions of `Section`, `Card`, `FormSection`
  and `FormActions` say when to use each one and agree with it.
- The Forms sample on `/DesignSystem` shows the rule: a card with two form parts, a divider and
  the buttons.

## Out of scope

- A build check that enforces the rule. Steven wants the pages fixed first and will decide on
  enforcement afterwards. In `work.md`, note what a check could test and which pages would need
  an exception.

## Checklist

- [x] Button spacing fixed in the shared form components
- [x] AI, Authentication, Footer links and Profile follow the rule
- [x] Setup uses the shared card, or its Design region says why not
- [x] New role, Role detail and Feedback checked for the button fault
- [x] Remaining pages checked against the rule
- [x] Rule written in the `tw-blazor` skill, component regions agree
- [x] Forms sample shows the rule
- [x] Screenshots of every changed page, light and dark, and at 390 pixels wide, looked at
      for button spacing and cards inside cards
- [x] Notes for a later build check in `work.md`

## Resume note

2026-12-30

```text
The work is good and the button spacing is right. Resume from the pushed branch; do not start over.
Fix the evidence line that parked the walk, and four small things seen in the screenshots.

1. Evidence gate: the readme line of `designsystem-forms.png` ends with
   `covers FormsSample, DesignSystemPage, DesignSystemParts`. The gate ignores the whole clause
   when it names a file that is not one of the changed UI files. End the line with
   `covers FormsSample` only. Check the other covers clauses for the same mistake.
2. `/Admin/AI`, "Answer scope": the description sits lower under the title than in the other
   cards of the page. Make the distance the same.
3. `/Profile`: the first card is titled "Profile", then shows "Profile picture", then "Profile"
   again. The picture has its own buttons and is not part of the form that Save saves, so by
   the card rule it is a section of its own. Give it its own card, titled "Profile picture",
   and let the form's card start with its "Profile" part, without the repeated title. Keep
   the `data-qa` attributes and the loading state.
4. Forms sample on `/DesignSystem/forms`: the introduction touches the "Profile" heading under
   it; add the normal space between them. Its text still names `--twe-space-12` for the gap
   between form parts, but the component now uses `--twe-space-6` on each side of the divider.
   Say what the component does.
5. New role, Role detail and the form on `/Feedback` changed their look through the shared
   component but have no screenshot. Add one light desktop screenshot of each.

Take new screenshots of the pages changed by 2, 3 and 4, look at them, run the tests of those
pages again, and commit.
```
