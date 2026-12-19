# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: af42edb54c4cb3fcffe8b1548815dfa7b73e41fd..104f0f88feb7c05ad7430aaf5be018cb4c931321
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-aggregate-pattern/SKILL.md:177

Fixed in 63e3edb64 (confirmed in round 2). ProfileAvatar is in the modelled list, and the «Row» bullet documents the namespace, SchemaName, principal and length behaviour of RowForeignKey UsePrincipalMapping. Round 3's delta leaves it intact.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/domain-model-emitter.cs:32

Fixed in 63e3edb64 (confirmed in round 2). The Design regions of both emitters describe the UsePrincipalMapping exceptions, and the descriptions match the code. Round 3 did not touch them.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: .template.config/template.json:149

Fixed (confirmed in round 2). work.md records that `./bin/dev template-smoke --variant SmokeNoPostgres` passed, with PDB and DLL evidence that the row compiles without an EF mapping.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-aggregate-pattern/SKILL.md:177

Fixed in 1f10d62c3. The stale bullet is gone from the 'not modelled yet' list. A modelled-list bullet names feedback-attachment-bytes-model.cs and feedback-attachment-bytes-domain.cs, says Create validates input and the blob store writes the payload separately, and has a why: note for 638-010 review M4. Checked against feedback-attachment-bytes-domain.cs:21 and ef-feedback-attachment-blob-store-infrastructure.cs:52.

## Reviewer summary

I reviewed round 3 of task 638-010 (effort 1, general axis) at 104f0f88f. The scope is the fix delta af42edb54..104f0f88f: product commit 1f10d62c3, which changes only skills/tw-aggregate-pattern/SKILL.md, and the kanban landing commits. I did not run a build, a test, an audit or a hook. I used ganda context, read-only git and rg.

M4 is fixed. The FeedbackAttachmentBytes bullet is gone from the 'not modelled yet' list, which now holds only TimeWarp.Identity. A new bullet in the modelled list names feedback-attachment-bytes-model.cs and the partial feedback-attachment-bytes-domain.cs, with a why: note for 638-010 review M4. I checked its claims against the code:
- Create validates its input (ArgumentException.ThrowIfNullOrWhiteSpace at feedback-attachment-bytes-domain.cs:21).
- The EF blob store writes the payload through FeedbackAttachmentBytes.Create on its own (ef-feedback-attachment-blob-store-infrastructure.cs:52).

M1, M2 and M3 stay fixed, as recorded in round 2. This delta does not touch them.

The implementer's '#### Round 2 fix' record in work.md covers the change: a documentation-only edit with dev build, lint-skills and audit passing. Round 1 checked the Goal restatement and found no misread. I found nothing new. I added a '#### Review disposition' section under ## Results in work.md: 3 rounds, 4 suggestions all fixed, 0 open, disposition clean. I left it unstaged for the host. No evidence screenshots were listed.
