# Round 2 — general

2026-12-18. Effort 3. Reviewed 65eb532e9 and f57249d30 against round 1 and the updated validation record.

## Summary

The RFC and fold-in remain within the original goal. The reader, profile and Role goldens support the revised distinction between reader errors and missing model options. The attachment Design correctly describes the validation boundary, and the tally preserves the three 7D proposals separately from the author's decision. Two inconsistencies remain in guidance for the child tasks.

## Issues

### M4 — Severity: suggestion — Status: open

Opportunity. At `source/container-apps/web/features/feedback/feedback-attachment-domain.cs:20` the new Design says the entity and store state the same conditions. For an unlinked attachment, instance Link has no caller identity to compare and rejects an empty item ID (lines 116–126). TryLinkAsync filters by owner and unlinked status without that empty-ID guard (`ef-feedback-attachment-store-infrastructure.cs:76–88`). Someone porting the attachment could incorrectly rely on Link for the owner check. Delete the equivalence claim and retain the statement that the store bypasses both methods. In 636-004 verify wrong-owner rejection through the store separately from empty-ID rejection through Link.

### M5 — Severity: nit — Status: open

Opportunity. `kanban/to-do/636-002-emit-indexes-defaults-and-jsonb-string-lists/task.md:47` and `kanban/to-do/636-005-emit-enum-as-string-and-private-value-object-constructors/task.md:51` still instruct authors to remove refusal claims for all their facets. Following only that instruction after adding indexes or enum storage leaves those facets listed as unavailable under “Not expressible”. Point both instructions at “Refused vs. not expressible” and require checking both lists against each child’s generated-output and diagnostic tests.
