# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: af42edb54c4cb3fcffe8b1548815dfa7b73e41fd..104f0f88feb7c05ad7430aaf5be018cb4c931321
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: skills/tw-aggregate-pattern/SKILL.md:177

Fixed in 63e3edb64 (confirmed in round 2). ProfileAvatar is in the modelled list, and the «Row» bullet documents the namespace, SchemaName, principal and length behaviour of RowForeignKey UsePrincipalMapping. Round 3's delta leaves it intact.

### M2 — Severity: suggestion — Status: fixed

- Location: source/analyzers/timewarp-architecture-analyzers/generators/domain-model-emitter.cs:32

Fixed in 63e3edb64 (confirmed in round 2). The Design regions of both emitters describe the UsePrincipalMapping exceptions, and the descriptions match the code. Round 3 did not touch them.

### M3 — Severity: suggestion — Status: fixed

- Location: .template.config/template.json:149

Fixed (confirmed in round 2). work.md records that `./bin/dev template-smoke --variant SmokeNoPostgres` passed, with PDB and DLL evidence that the row compiles without an EF mapping.

### M4 — Severity: suggestion — Status: fixed

- Location: skills/tw-aggregate-pattern/SKILL.md:177

Fixed in 1f10d62c3. The stale bullet is gone from the 'not modelled yet' list. A modelled-list bullet names feedback-attachment-bytes-model.cs and feedback-attachment-bytes-domain.cs, says Create validates input and the blob store writes the payload separately, and has a why: note for 638-010 review M4. Checked against feedback-attachment-bytes-domain.cs:21 and ef-feedback-attachment-blob-store-infrastructure.cs:52.

## Reviewer notes

Scope: the fix delta af42edb54..104f0f88f. The only product change is commit 1f10d62c3 in skills/tw-aggregate-pattern/SKILL.md (+5/-2). The rest is host-written kanban files and the implementer's work.md record. No executable code, tests or template config changed.

M4 is fixed. FeedbackAttachmentBytes moved from the 'not modelled yet' list to the modelled list. The new bullet is accurate against the code: the model file and partial exist under web/features/feedback/, Create guards storageKey (feedback-attachment-bytes-domain.cs:21), and the EF blob store writes the payload through FeedbackAttachmentBytes.Create (ef-feedback-attachment-blob-store-infrastructure.cs:52). The remaining 'not modelled yet' list (TimeWarp.Identity) still fits its intro sentence.

M1 through M3 stay fixed. The recorded validation in '#### Round 2 fix' (build, lint-skills, audit) covers a documentation-only skill edit. I raised no new findings. No Violations and no open Opportunities. Disposition: clean.
