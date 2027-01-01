# Add print-sheet report layout

Lands-with: 731

## Description

Add the report page task 731 resolved. `--twe-print-paper` and `--twe-print-ink` are already in both theme blocks of `web-spa/wwwroot/css/tokens.css`, and `skills/tw-blazor-css-strategy` already states the print rule. This task adds the route and the components. Do not re-open the RFC. Locate it with `find kanban -type f -path '*/731-rfc-shared-blob-storage-document-import-export-pipeline/rfc/rfc.md'` (exactly one match). Decision 5 refined is binding.

Do not add a PDF library. Do not add a headless browser. Browser print does not close task 665's requirement to render PDF independently of Blazor. Do not add a second `RecipientPreferences` type. Task 726 names language, culture, time zone, and calendar.

## Checklist

- [ ] The report route uses the empty layout from `tw-blazor-layout`, so `TimeWarpPage` is not on that page
- [ ] Print rules live in the report component's `*.razor.css` inside `@media print`. Paper size uses a named `@page`. No `<style>` element. No global `print.css`
- [ ] Paper and ink read `var(--twe-print-paper)` and `var(--twe-print-ink)`. Do not give the dark-theme block a different print color
- [ ] The page takes explicit culture, calendar, language, and time zone. It does not read `CultureInfo.CurrentCulture` or a Blazor circuit
- [ ] Verify an English sheet and a Thai sheet, including a Thai-capable font and pagination. Do not embed a commercial font

## Notes

The font stack names a face that covers Thai script. A missing translation is task 665's build diagnostic, not a fallback string invented here.
