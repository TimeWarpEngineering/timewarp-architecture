# Make web app page sections cards and keep form dividers inside them

## Description

Web pages have no written rule for when a section is a card and when a divider line separates
sections. `/admin/microsoft-365` uses cards and `/Admin/AI` uses bare divider sections. On form
pages the action buttons also touch the divider and crowd the next heading.

Write the rule down, make the pages follow it, and fix the spacing in the shared components.

## Requirements

### The rule

1. Every top-level block on a page is a card (`Section`, `Card` or `FormContainer`), whether it
   is editable, read-only or a list.
2. A block that saves or acts on its own is its own card, with its buttons inside that card.
3. `FormSection` is used only inside a card, to group the fields of a form. Its divider separates
   groups inside the card. A card never ends with a divider.
4. Cards are not nested as sections. An item row such as `IntegrationCard` inside a section is
   not a section and stays.
5. Full-screen pages such as sign-in keep their single card.

Most pages already follow this (New role, Role detail, Profile, the Feedback filing form and
the design system Forms sample).

### Pages known to break it

- `/Admin/AI`: every block is a bare `FormSection`.
- `/Admin/Authentication`: the read-only Microsoft 365 block and the settings form are bare.
- `/Profile`: the Chat target block is outside a card.
- `/Admin/FooterLinks`: no card.
- `/todoitems/{id}`: a card inside a card.

Check every other page too; this list comes from reading the code, not from viewing each page.

### Spacing

Buttons never touch a divider, a card edge or a heading, and cards have a gap between them.
Fix this in the shared components, not with page CSS.

Cause, from the CSS: card 234 round 1 removed the top margin of `FormActions` because
`FormSection` has bottom padding, but that padding is above the border.
`FormSection:last-of-type` also sets the bottom margin to 0, so a section alone in its
`EditForm` leaves no gap below the line.

### Keeping it

- State the rule once, in `skills/tw-blazor/SKILL.md`, and make the Design regions of
  `Section`, `FormSection` and `FormActions` agree with it.
- Add a build check or test that fails on a page with a `FormSection` outside a card, if a
  reliable one fits. If none does, say why in Results.

## Checklist

- [ ] Rule written in the skill and Design regions
- [ ] Shared components fixed so buttons and cards are spaced
- [ ] Pages that break the rule changed; every other page checked
- [ ] Build check or test added, or the reason recorded
- [ ] Screenshots of each changed page in `evidence/`, with no button touching a line or heading
- [ ] `dev build`, tests, `dev lint-skills` and `dev template-smoke` pass

## Session

- Created: 76f70b55-d414-462e-be08-50af4e670bda (2026-12-31)

## Notes

Existing screenshot of the fault:
`kanban/done/700-keep-what-people-typed-and-show-the-error-when-a-save-or-load-fails/evidence/ai-page.png`.
Keep the `data-qa`, `data-*` and element id hooks on the changed sections
(`setup-assistant-enabled` is one).
