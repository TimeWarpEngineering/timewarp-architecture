# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: a890c9d4b08d6e35d9d2665cb3a4d4d0b2d01bd9..af42edb54c4cb3fcffe8b1548815dfa7b73e41fd
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 3 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-aggregate-pattern/SKILL.md:177

Fixed in 63e3edb64. ProfileAvatar is now in the modelled list, naming profiles-model.cs and profile-avatar-domain.cs. The «Row» bullet says 'By default' the class and mapping share the holder namespace, and documents RowForeignKey UsePrincipalMapping: the principal's Infrastructure namespace, the reused SchemaName, the aggregate-root principal in the same named schema, and literal lengths with no constants. Both edits have why: notes for 638-010.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/domain-model-emitter.cs:32

Fixed in 63e3edb64. The Design regions of domain-model-emitter.cs and entity-type-configuration-emitter.cs now describe the UsePrincipalMapping exceptions: no length constants (MaxLengthConstant returns null), a literal HasMaxLength, ToTable reading <Principal>EntityTypeConfiguration.SchemaName with no own SchemaName, and the shared Infrastructure namespace. These match the code paths at domain-model-emitter.cs:83 and entity-type-configuration-emitter.cs:88.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: .template.config/template.json:149

Fixed. work.md '#### Round 1 fixes' records `./bin/dev template-smoke --variant SmokeNoPostgres` passing. The generated web-domain PDB contains ProfileAvatar.g.cs and profile-avatar-domain.cs, and the infrastructure DLL and PDB contain no ProfileAvatarEntityTypeConfiguration. That covers the postgres-off variant the removed exclusions affect.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: skills/tw-aggregate-pattern/SKILL.md:200

Opportunity (documentation drift introduced by the M1 fix). The fix pass rewrote the 'These types are **not modelled yet**' list. Its last bullet is now '**FeedbackAttachmentBytes** belongs in its own «Row» so ordinary attachment reads skip the payload.' But FeedbackAttachmentBytes is already a modelled «Row»: source/container-apps/web/features/feedback/feedback-attachment-bytes-model.cs (task 638-009, merged at this branch's base 3999a8232) defines it with Row(Table: "feedback_attachment_bytes", Schema: "feedback"). The skill ships in generated apps, so an agent reading it will think the row is still hand-written and waiting on a 638 child task. Fix: delete that bullet from the 'not modelled yet' list, and add a modelled-list bullet like the others. The bullet names feedback-attachment-bytes-model.cs and its partial feedback-attachment-bytes-domain.cs, says the blob store writes the payload so ordinary attachment reads skip it, and has a why: note (638-010 review M4).

## Reviewer summary

Round 2 review of task 638-010 (effort 2, general axis) at af42edb54. I reviewed the fix delta a890c9d4b..af42edb54: product commit 63e3edb64 plus the kanban landing commit, checked against the round 1 findings, task.md and the updated work.md Results. Per the contract I ran no build, test, audit or hook. My commands were ganda context, read-only git, rg and sed.

All three round 1 findings are fixed:
- M1 is fixed. In skills/tw-aggregate-pattern/SKILL.md, ProfileAvatar is now in the modelled list, with its holder profiles-model.cs, the cascade key and the partial profile-avatar-domain.cs. The «Row» bullet says 'By default' the class and configuration share the holder namespace. It documents RowForeignKey(..., UsePrincipalMapping: true): the principal's Infrastructure namespace, the reused SchemaName, the requirement for an aggregate-root principal in the same named schema, and literal lengths with no constants. Both edits carry why: notes.
- M2 is fixed. The Design regions of domain-model-emitter.cs and entity-type-configuration-emitter.cs now state the UsePrincipalMapping exceptions, and these match the code at domain-model-emitter.cs:83 and entity-type-configuration-emitter.cs:88.
- M3 is fixed. work.md records `./bin/dev template-smoke --variant SmokeNoPostgres` passing. The record confirms that the generated ProfileAvatar.g.cs and profile-avatar-domain.cs compile into web-domain, with no ProfileAvatarEntityTypeConfiguration in infrastructure.

One new finding, M4 (suggestion, open): while fixing M1, the fix pass rewrote the 'not modelled yet' bullet so it now lists FeedbackAttachmentBytes alone (SKILL.md:200). FeedbackAttachmentBytes was already ported to a Ramani «Row» by 638-009 (feedback-attachment-bytes-model.cs at the base). So the new line tells agents in generated apps that a modelled row is still hand-written. The fix is one line: move it into the modelled list or delete the bullet.

The Goal restatement was checked in round 1 and was not misread. A fix pass is needed for M4.

## Reviewer detail

fix pass needed for open findings M4
