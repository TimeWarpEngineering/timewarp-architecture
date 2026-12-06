# Round 1 — general
**Date:** 2026-12-07
**Scope reviewed:** branch `task/573-analyzer-a-guid-named-as-an-id-must-be-a-typed-id` vs `master`, plus the eleven screenshots under `evidence/`

## Summary

TWA0056 reports a `Guid` or `Guid?` field, property, or parameter named `Id` / `…Id`, a `Guid` collection named `…Ids`, a Razor `@code` member of that shape, and an `[ApiRoute]` segment `{…Id:guid}`, unless the member carries `[ExternalId(reason)]` with a non-blank reason. The tree is converted: principal and role ids use the existing typed ids, link and attachment ids moved to web-ids under names TWA0023 accepts, new ids cover todos, WebMCP calls, and Ask conversations, and Entra and correlation Guids are marked external. TWA0033 now rejects a `Guid` item id. The recorded build, template smoke, skill lint, version check, and the listed test files cover that change. The skill page that states the rule still shows `{Id:guid}` as a correct constraint, and the filer feedback item page's title does not name the item.

## Issues

### Issue 1 — Severity: suggestion
- File: skills/tw-web-api-contracts/SKILL.md:433
- Description: The validation checklist still lists `{Id:guid}` as a correct `[ApiRoute]` constraint, and the attribute table at line 86 leads with `{Id:guid}` → `Guid Id`. TWA0056 reports that segment. `references/typed-ids.md` and the later paragraph in `references/route-grammar.md` say to write `{AgentHumanLinkId:AgentHumanLinkId}`, but `route-grammar.md:22` still calls `api/items/{ItemId:guid}` valid with the caveat thirty lines below. An agent following the checklist writes a route the new rule rejects.
- Suggestion: Make the checklist and the attribute-table example a typed-id segment, and move the "valid" grammar example off an id-named `:guid` token (or say on that line that TWA0056 rejects it).
- Status: open

### Issue 2 — Severity: suggestion
- File: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackItemPage.razor:51
- Description: On the filer permalink, the page title, the breadcrumb, and the section title are all "Feedback". The card then shows an unlabeled Guid (`01a24ca0-ae7d-74d7-9794-65f1c6040053`), a bare "Complaint", and "Status: New" before the item title "Picker and paste". The permalink's link text is the raw path. The same capture is `evidence/feedback-item-page.png` and `evidence/feedback-body.png`. The admin item page in this set labels Kind, Status, Severity, and Owner and puts the item title in the heading.
- Suggestion: When the item is loaded, use its title as the page heading, label the receipt id and the kind, and give the permalink a word of link text instead of the raw route.
- Status: open
