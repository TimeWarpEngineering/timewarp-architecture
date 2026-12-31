# Generate cross-model associations and deletion policies for feedback and principal references

## Description

Resolve the feedback deferral in RFC 724 (PR #935, rfc/rfc.md:458). Make explicit UML links across class models authoritative for deletion while preserving the existing feedback lifecycle. Task 735 (#937) added entity composition. An optional attachment link can be severed without deleting the attachment, so it does not have that lifetime.

## Propagation

likely

## Evidence

Under source/container-apps/web/features/feedback, feedback-items-model.cs:27 and feedback-attachments-model.cs:23–24 declare typed IDs. The latter documents CM009. feedback-attachment-entity-type-configuration-infrastructure.cs:40–43 supplies the cascade manually. The ordinary association defaults in skills/tw-aggregate-pattern/references/ownership-and-deletion.md:19–20 must remain intact.

## Checklist and acceptance criteria

- [x] Resolve explicitly qualified target model, class, role, key and FK end deterministically across definitions, independent of discovery order. Bind existing typed properties once. Emit actionable diagnostics for missing, ambiguous, duplicate, incompatible or conflicting declarations. An ID suffix alone creates no edge or FK.
- [x] Model both OwnerPrincipalId references and the optional FeedbackAttachment.FeedbackItemId link. Distinguish logical external references from enforceable FKs. Preserve existing schemas, conversions, indexes, strict-mode ownership and legacy roots. Do not infer aggregate ownership from a principal reference.
- [x] Generate the linked attachment cascade from an explicit, narrowly validated policy. Keep ordinary association Cascade invalid outside that case. Remove duplicate handwritten mapping when generated. Verify unlink keeps the attachment with a null link, deleting an item deletes only still-linked attachments, and attachment deletion leaves the item intact.
- [x] Ensure feedback deletion never deletes principals and principal deletion never cascades to feedback or silently clears required IDs. Inventory existing data, including missing principals, before tightening constraints. Preserve historical IDs and rows. Document a safe validation, remediation and rollback path or retain logical references where a physical FK is unsafe.
- [x] Add generator positive and negative tests and PostgreSQL integration tests using the actual feedback mappings. Check catalog constraints and surviving rows from fresh contexts after loaded and unloaded tracked deletes, ExecuteDelete and direct SQL. Include unlinked uploads, unrelated rows, stale principal IDs and rollback. Verify existing activity composition and task 735 identity, guard and version behavior.
- [x] Update model guidance and record targeted tests, clean dev build, template smoke and skill lint.

## Notes

Keep this independent of recursive ownership. Document the Ramani boundary and handle external resolution in Architecture without disabling CM009 globally. No release or migration automation project.

## Session

- Created: 61300 (2026-12-31)
