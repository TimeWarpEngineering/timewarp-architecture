# Round 2 — merged findings

2026-12-18. Source for all findings is general.

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 3 | 0 |
| nit | 1 | 0 | 0 |

## Evidence

Reviewed the fix commits 65eb532e9 and f57249d30, the task and restated goal, and the post-merge validation record. The implementer recorded a clean build, one passing feedback mapping test, 17 passing skill checks and 47 passing audit checks. No gates rerun. No screenshots supplied.

## Issues

### M1 — Severity: suggestion — Status: fixed

The skill now separates TWE021 from missing profile options. The child tests require checking emitted configuration and constructor visibility. This matches domain-class-reader.cs:311,353–358, domain-profile-model.cs:73–109 and the Role goldens.

### M2 — Severity: suggestion — Status: fixed

The erroneous immutability and save-time validator claims are gone. AggregateDbContext resolves roots for validation, and the two bulk updates bypass SaveChanges. M4 concerns a new statement about instance method checks.

### M3 — Severity: suggestion — Status: fixed

The tally at rfc/rfc.md:304 matches ballots at lines 226, 241, 255 and 276. The author separately resolves refined 7A.

### M4 — Severity: suggestion — Status: open

Opportunity. At `source/container-apps/web/features/feedback/feedback-attachment-domain.cs:20` the new Design says the entity and store state the same conditions. For an unlinked attachment, instance Link has no caller identity to compare and rejects an empty item ID (lines 116–126). TryLinkAsync filters by owner and unlinked status without that empty-ID guard (`ef-feedback-attachment-store-infrastructure.cs:76–88`). Someone porting the attachment could incorrectly rely on Link for the owner check. Delete the equivalence claim and retain the statement that the store bypasses both methods. In 636-004 verify wrong-owner rejection through the store separately from empty-ID rejection through Link.

### M5 — Severity: nit — Status: open

Opportunity. `kanban/to-do/636-002-emit-indexes-defaults-and-jsonb-string-lists/task.md:47` and `kanban/to-do/636-005-emit-enum-as-string-and-private-value-object-constructors/task.md:51` still instruct authors to remove refusal claims for all their facets. Following only that instruction after adding indexes or enum storage leaves those facets listed as unavailable under “Not expressible”. Point both instructions at “Refused vs. not expressible” and require checking both lists against each child’s generated-output and diagnostic tests.

## Duplicates / conflicts

The general reviewer and helper agreed on both follow-ups. Each is counted once.
