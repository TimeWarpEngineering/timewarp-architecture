# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: a890c9d4b08d6e35d9d2665cb3a4d4d0b2d01bd9..af42edb54c4cb3fcffe8b1548815dfa7b73e41fd
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: skills/tw-aggregate-pattern/SKILL.md:177

Fixed in 63e3edb64. ProfileAvatar is now in the modelled list, naming profiles-model.cs and profile-avatar-domain.cs. The «Row» bullet says 'By default' the class and mapping share the holder namespace, and documents RowForeignKey UsePrincipalMapping: the principal's Infrastructure namespace, the reused SchemaName, the aggregate-root principal in the same named schema, and literal lengths with no constants. Both edits have why: notes for 638-010.

### M2 — Severity: suggestion — Status: fixed

- Location: source/analyzers/timewarp-architecture-analyzers/generators/domain-model-emitter.cs:32

Fixed in 63e3edb64. The Design regions of domain-model-emitter.cs and entity-type-configuration-emitter.cs now describe the UsePrincipalMapping exceptions: no length constants (MaxLengthConstant returns null), a literal HasMaxLength, ToTable reading <Principal>EntityTypeConfiguration.SchemaName with no own SchemaName, and the shared Infrastructure namespace. These match the code paths at domain-model-emitter.cs:83 and entity-type-configuration-emitter.cs:88.

### M3 — Severity: suggestion — Status: fixed

- Location: .template.config/template.json:149

Fixed. work.md '#### Round 1 fixes' records `./bin/dev template-smoke --variant SmokeNoPostgres` passing. The generated web-domain PDB contains ProfileAvatar.g.cs and profile-avatar-domain.cs, and the infrastructure DLL and PDB contain no ProfileAvatarEntityTypeConfiguration. That covers the postgres-off variant the removed exclusions affect.

### M4 — Severity: suggestion — Status: open

- Location: skills/tw-aggregate-pattern/SKILL.md:200

Opportunity (documentation drift introduced by the M1 fix). The fix pass rewrote the 'These types are **not modelled yet**' list. Its last bullet is now '**FeedbackAttachmentBytes** belongs in its own «Row» so ordinary attachment reads skip the payload.' But FeedbackAttachmentBytes is already a modelled «Row»: source/container-apps/web/features/feedback/feedback-attachment-bytes-model.cs (task 638-009, merged at this branch's base 3999a8232) defines it with Row(Table: "feedback_attachment_bytes", Schema: "feedback"). The skill ships in generated apps, so an agent reading it will think the row is still hand-written and waiting on a 638 child task. Fix: delete that bullet from the 'not modelled yet' list, and add a modelled-list bullet like the others. The bullet names feedback-attachment-bytes-model.cs and its partial feedback-attachment-bytes-domain.cs, says the blob store writes the payload so ordinary attachment reads skip it, and has a why: note (638-010 review M4).

## Reviewer notes

Scope: the fix delta a890c9d4b..af42edb54 (product commit 63e3edb64: skills/tw-aggregate-pattern/SKILL.md, the Design regions of domain-model-emitter.cs and entity-type-configuration-emitter.cs, and work.md Results). No executable code changed in this delta.

M1 is fixed. The ProfileAvatar modelled bullet and the UsePrincipalMapping documentation in the «Row» bullet are accurate against domain-model-reader.cs:218-221 (an aggregate root in the same named schema, refused otherwise) and domain-profile-model.cs:134. The existing line 138 ('the separate ProfileAvatar mapping reads its SchemaName') still holds for the generated mapping.

M2 is fixed. Both emitter Design regions now state the no-constant, literal-HasMaxLength, principal-SchemaName and shared-namespace exceptions, and these match the code at domain-model-emitter.cs:83 and entity-type-configuration-emitter.cs:88.

M3 is fixed. A SmokeNoPostgres variant run is recorded, with PDB and DLL evidence that the row and partial compile without an EF mapping.

New M4 (open suggestion): the rewritten 'not modelled yet' list now names only FeedbackAttachmentBytes. That type is already a Ramani «Row» (feedback-attachment-bytes-model.cs from 638-009), so the line is stale guidance in a shipped skill. The fix pass wrote this line while fixing M1, so it falls within this round's scope. No Violations. One open Opportunity.
