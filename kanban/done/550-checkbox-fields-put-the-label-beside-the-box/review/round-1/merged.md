# Round 1 — merged findings
**Date:** 2026-12-01
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues

### M1 — Severity: nit — Status: wontfix
- File: source/container-apps/web/projects/web-spa/features/design-system/samples/FormsSample.razor:10
- Description: The Forms catalog card lists "FormSection / FormField / FormGrid / FormActions" and does not name `CheckboxField`. `skills/tw-blazor/SKILL.md` now names it in the same sentence.
- Suggestion: Add `CheckboxField` to that sentence, or a pointer to the Checkboxes entry.
- Source: general
- Disposition notes: wontfix (review oracle). The Checkboxes entry sits right after Forms in the same catalog group and states the rule and TWA0052. The skill is the rule's home, and TWA0052 enforces it at build time. A fix pass and a second review round for one word of catalog copy is not worth it. A later edit to `FormsSample.razor` can pick it up.

## Duplicates / conflicts

- None (single reviewer).

## Evidence

I opened each screenshot and judged it as a product page (title against content, placement,
copy):

- `evidence/checkbox-field.png`: element crop of the Checkboxes sample. Four rows: checked
  "Notifications", unchecked "Email me a copy", disabled "Required by organization policy"
  (greyed box and muted label), and "Show on events page" with the muted hint "Make this event
  visible on your profile." starting at the label's left edge. Each box is on the left with its
  bold label on the same line, vertically centered. This matches the requested form.
- `evidence/checkboxes-sample.png`: `/DesignSystem/checkboxes`. The "Design System" title,
  "Checkboxes" breadcrumb, and active "Checkboxes" nav item under FORMS match the content. The
  card copy explains the rule and names TWA0052. The Usage snippet shows `CheckboxField` with
  `@bind-Value`, `Label`, and `Hint`.
- `evidence/authentication-page.png`: `/Admin/Authentication`. The "Authentication" title matches.
  Under "Microsoft 365 sign-in policy", "Offer Microsoft 365 sign-in" and "Allow first-time
  Microsoft 365 bootstrap" now show box-then-label on one line, and the following stacked
  `FormField`s (Accepted tenants, Passkey prompt) are unchanged. The row gap matches the rest of
  the form.
- `evidence/profile-page.png`: `/Profile`, scrolled to Preferences. Language / Region / Theme
  stay stacked `FormField`s, and "Notifications" is box-then-label on one line. The page title is
  scrolled out of view in the capture, but the "Profile" nav item is active and the section copy
  ("Language, region, theme, and notifications.") matches.
- `evidence/feedback-list-page.png`: `/Feedback`. The "Feedback" title matches. "Email me a copy"
  sits below Attachments as box-then-label. The form spacing is consistent.
- `evidence/form-field.png`: `/DesignSystem/forms` reference view. Stacked `FormField` labels,
  the Agent badge, and hints are unchanged. The capture was taken before the shell finished
  loading (anonymous avatar, "Account" user card, footer spinner). That is an evidence-timing
  artifact, not a product defect. The card copy is the M1 nit.
