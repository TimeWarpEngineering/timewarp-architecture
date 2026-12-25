# Research optional Entra profile sync for generated apps

## Description

Decide whether Architecture should offer reusable opt-in synchronization of selected profile attributes from an explicitly linked Microsoft 365 account. Compare that narrower capability with a tenant-wide Microsoft Graph directory feed for workforce onboarding. Use the existing Crunchit planning and implementation history as a consumer case, and produce a recommendation and implementation task breakdown. Application authorization stays local and identity continues to use tenant ID and object ID, without email-based linking.

## Checklist

- [ ] Build an evidence table for Crunchitfs/crunchit tasks 008 and 008-001 through 008-004, especially 008-002 Graph delta and 008-003 Staff mappings, plus Done 033-006, 047 and 060. Cite the actual task paths, current checkout revision, source and runnable verification where feasible. Distinguish historical mock integration commands, live seed-backed reads, the regenerated template baseline, and features truly present today. Verify whether current source has any Graph client, cursor, worker, field mapping or mock scaffolding before treating an old card as implemented.
- [ ] Revisit Architecture RFC 219 Decision 5 A′ and its product versus template responsibility. Compare per-linked-account profile refresh with whole-directory Graph delta as separate capabilities. For the latter examine tenant-wide app-only permissions, cursor/restart/deletion and deprovisioning semantics. Keep Staff lifecycle, filtering, jobs, titles, assignments and business policy owned by the consumer unless a reusable contract is justified by evidence.
- [ ] Describe opt-in per-account sync for display name, email and selected fields. Compare token claim and least-privilege delegated Graph sources, permissions and consent, sign-in or manual triggers, provenance and last-updated metadata, local edits and conflicts, stale or missing claims, multiple linked accounts and source precedence, and recovery or unlink. Specify data minimization, retention and visibility, with no change to application roles, no role/group import, and no auto-link by email. Coordinate with 674's multiple credentials while keeping linking and profile sync separate.
- [ ] Recommend whether to ship an opt-in template feature or leave the feature product-owned. Give a concrete Crunchit adoption and migration mapping for existing planned tasks and separate reusable work from Staff-specific rules. Identify what work can be adopted instead of duplicated and what remains necessary, with prerequisites and proposed implementation cards and verification gates. Deliver a maintainer research record using generic examples for any future shipped content. Keep the consumer checkout read-only.

## Notes

Steven leans towards keeping the shared parts in the template, with only CrunchIt's own staff rules left in CrunchIt (2026-12-25). This is a leaning, not a decision. This task stays research: test it against the evidence, and say so if the evidence points the other way. CrunchIt 008, 008-001, 008-002 and 008-003 now wait for this task. Account locking is separate work in 704.

References are in the Crunchitfs/crunchit To Do kitchens for 008 and 008-001 through 008-004 and Done kitchens for 033-006, 047 and 060. In Architecture read the Done 219 RFC Decision 5 and To Do 674. Current Architecture sign-in refreshes only the credential AccountHint and leaves the local principal profile alone. Compare that behavior to current consumer source rather than relying on historical filenames in RFCs.
