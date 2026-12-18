# Work

## Goal (implementer restatement)

- Steven (2026-12-18): we want every entity modelled with Ramani and its structure source generated, the way Role is (tasks 580, 585, 586, 596; `features/admin/roles/roles-model.cs`, golden under `goldens/domain-model/roles/`, pattern in `skills/tw-aggregate-pattern` "Model-sourced aggregate"). Today Role is the only one.
- This host task runs the rfc routine (`tw-rfc-ballot`): an RFC under `rfc/` that settles the open decisions below by ballot, then fold-in on this same task.
- The fold-in turns the resolutions into the skill and Design regions and breaks the port into child tasks of this one.
- The children do the code.
- This task writes no product code.
- Inventory (2026-12-18, origin-home): classes deriving `Entity<>` plus `DbSet<>` registrations. In-memory-only feature state isn't counted. The RFC re-checks this list.
- Hand-written domain entities (7): Profile, FeedbackItem, FeedbackAttachment, AgentHumanLink, Principal, Credential, SiteSettings.
- Persistence rows with no domain class (9): `PrincipalRoleAssignment`, `PrincipalAgentScopeGrant`, `ProfileAvatar`, `FeedbackAttachmentBytes`, `CreditBalance`, `CreditDebit`, `CreditReceipt`, `ConsumedPaymentReference`, `ProtectedSecret`. `DataProtectionKey` is ASP.NET's own and stays out.
- Decision 1. Hand-written exemplar. Does Profile move to a model? If every aggregate is model-sourced, what does `tw-aggregate-pattern` keep as the hand-written example, if anything, and what is the rule for a future aggregate that can't be modelled?
- Decision 2. The identity library. Principal, Credential and SiteSettings live in `timewarp-identity`, a packaged library. The domain profile and the generators sit in the web app and `timewarp-architecture-analyzers`. Options include moving the profile to a shared package the library references, or keeping the library hand-written. Effect on the library's package consumers.
- Decision 3. Persistence-only rows. Which of the 9 become entities inside an aggregate and which stay plain rows outside the domain? What's the rule?
- Decision 4. Credits and payments. `CreditBalance`, `CreditDebit`, `CreditReceipt` and `ConsumedPaymentReference`: one ledger aggregate, several, or plain rows?
- Decision 5. FeedbackAttachment. Child entity of FeedbackItem, or its own aggregate?
- Decision 6. Generator gaps. For each entity, what its structure needs that the domain profile and generators don't support yet. Gaps become generator tasks that come before the ports that need them.
- Decision 7. Breakdown and order. One child task per aggregate or a different split; which goes first; `## Depends on` edges between them.
- Out of scope: changing behavior. Domain behavior stays hand-written. A port keeps the schema the same, or ships the migration it needs and says why.
- RFC at `rfc/rfc.md` with an evidence matrix that has real paths, objective bugs separated from decisions, and the numbered decisions above.
- Ballot roster: codex gpt-6.3-astra (`advisor-codex`), grok grok-4.7 (`advisor-grok`), agy gemini-4-neon-high (`advisor-antigravity`), plus one adversarial `advisor-codex`. Each ballot names the model. Retry once on failure, then stop before the tally. Do not substitute a model. The author's lean is not a ballot.
- A tally, and recorded reasoning for every resolution where reviewers disagreed.
- Fold-in: `tw-aggregate-pattern` and the affected Design regions state the resolved rules.
- One child task per resolved unit of work under this task, each with `## Depends on` where order matters, written to Definition of Ready.

## Session
n- Round 4 general review, effort 1, Codex 01a2877a-10b0-7f51-809c-69cac3501eb5 (uncapped), with read-only record helper /root/record (gpt-6-luna).

- Round 2 general review, effort 3, Codex 01a28768-24d6-7cf0-aa16-93d8ef14f244 with read-only helper /root/general (gpt-6.2-sol), uncapped harness, host budget 200.

- Round 1 general review, effort 2, Codex 01a2875e-fda0-78f3-b7aa-69bbfe3f318c with read-only helper /root/general (gpt-6.2-sol), uncapped harness, host budget 120.

- RFC oracle: grok, this walk (2026-12-18).
- Created line stays in `task.md`.
- Ballot codex / openai / gpt-6.3-astra. Session 01a2871e-1a17-7b22-8410-15b67e7278a2.
- Ballot grok / xai / grok-4.7. The first consult hit max turns and wrote no ballot. One retry, same profile and model, voted. No substitute.
- Ballot antigravity / google / gemini-4-neon-high.
- Adversarial ballot: a second advisor-codex on gpt-6.3-astra, told to break a unanimous lean. Session 01a28722-bce1-71f1-a085-257bab51060b. It broke decision 2 (2B). The resolution keeps 2A. The reason is the structural mismatch (copy-on-get byte arrays, multi-valued attributes), not the EF gaps.
- Decisions 5, 6, and 7 also dissented. Resolutions are in `rfc/rfc.md`: attachment is a non-root «Entity» with the hand-written configuration kept; generator gaps are G1–G5 with a private value-object constructor and no generated non-root EF configuration; six children, no identity child.
- Children published to origin/master: 636-001 Profile, 636-002 G1–G3, 636-003 AgentHumanLink (depends on 636-002), 636-004 FeedbackAttachment, 636-005 G4–G5, 636-006 FeedbackItem (depends on 636-002 and 636-005).
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session e9b4086f-fdf0-4413-89b0-90795ae7a49b, max-turns 500, Done — 2026-12-18T04:17:04Z
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 120), artifacts general.md, merged.md — 2026-12-18T04:19:29Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 0f8a05df-2e59-4410-ab38-3d7bc365eb0b, max-turns 500, Done — 2026-12-18T04:26:58Z
- Implement oracle: implement-fix-3 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 47ac696c-342d-40c2-8252-17771d7284e5, max-turns 500, Done — 2026-12-18T04:37:26Z

- Round 3 general review, effort 1, Codex 01a28771-8e9f-7720-b74b-22cb25610167 with read-only validation helper /root/record (019edf61-b2f4-7973-8bf0-bf21c8bbedc2).
- Round 3 verification, effort 1, Codex 01a28772-76a3-7502-86be-528835026c28 with read-only helper /root/inspect.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 686114e0-54ae-439a-be07-27c30df67b4b, max-turns 500, Done — 2026-12-18T04:46:32Z

## Results

The ballot on which entities become Ramani models is folded into `skills/tw-aggregate-pattern` and the Design regions. Profile, AgentHumanLink, and FeedbackItem are model-sourced. FeedbackAttachment is a non-root «Entity» whose EF configuration stays hand-written, and its dead `Invariants` class is removed by child 636-004. Principal, Credential, and SiteSettings stay hand-written and off `IAggregateRoot`. The nine persistence-only rows stay plain, and the four credit and payment types stay one ledger store. Generator work is G1–G5 (indexes, defaults, a jsonb string list, enum-as-string, and an owned value object with a private constructor). Generated EF configuration for a non-root entity is not scheduled. Six children, 636-001 through 636-006, are published on origin/master. This task does not change behavior. The review fix pass separates generator gaps that fail the build (TWE021 reader errors) from facets the domain profile cannot express yet (indexes, defaults, enum storage, value-object keys, constructor visibility), which compile clean and must be proved by asserting the generated mapping and constructor. That split is in the skill and in the 636-002 and 636-005 specs. The FeedbackAttachment Design region now describes the real Create checks and conditional bulk writes, and the RFC tally labels the reviewer-proposed 7D votes as 7D.

### How to validate

**Smoke**

```bash
./bin/dev build
./bin/dev lint-skills
ganda repo audit --fix
```

**Expect**

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 238.9s (full log `artifacts/dev-logs/build.log`). Ran once on this tree.
- `./bin/dev lint-skills` — 17 skill(s) linted, 17 passed, and `skills/tw-web-api-contracts/evals/eval.yaml` valid.
- `ganda repo audit --fix` — pass: 47 passed, 0 failed, 0 warnings. The fix pass changed nothing.
- Implement pass (2026-12-18): the RFC, fold-in, and children were already on the branch. The only commit since the gates above is the kanban move to in-progress (renames only). `ganda repo audit --fix` on that tree: pass, 47 passed, 0 failed, 0 warnings, nothing changed. The build was not re-run: no source changed.
- Fix pass 2 (review round 1 M1–M3), tree after merging origin/master:
  - `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 171.0s.
  - `./bin/dev test tests/container-apps/web/web-infrastructure-tests/feedback-model-mapping-tests.cs` — PASS 1 passed, 0 failed (covers the FeedbackAttachment configuration; the production edit is a Design comment only).
  - `./bin/dev lint-skills` — 17 skill(s) linted, 17 passed.
  - `ganda repo audit --fix` — pass: 47 passed, 0 failed, 0 warnings; it changed nothing.
- Fix pass 3 (review round 2 M4–M5):
  - `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 339.9s.
  - `./bin/dev test tests/container-apps/web/web-infrastructure-tests/feedback-model-mapping-tests.cs` — PASS 1 passed, 0 failed (covers the FeedbackAttachment configuration; the production edit is a Design comment only).
  - `ganda repo audit --fix` — pass: 47 passed, 0 failed, 0 warnings; it changed nothing.
- Implement pass after the review-gate park (2026-12-18): no product change. Since the round-3 head `ee9570a74` only kanban files changed (review round 3, disposition, `task.md` Session note). `ganda repo audit --fix`: pass, 47 passed, 0 failed, 0 warnings; it changed nothing. Build not re-run: no source changed. The park is a host verdict-parse issue (`task.md` Session, timewarp-ganda 888); the reviewer must open `general.md` with `Scope reviewed: <base>..<head>`.
- No test file was added or edited. The production edits are Design comments. The build is the TWA0053/TWA0054 check. CI runs the full suite on the pull request.
- `skills/tw-aggregate-pattern` section "Which types are modelled" names the four groups (web roots, FeedbackAttachment, the identity library, the plain rows).
- On origin/master, `kanban/to-do/636-003-port-agent-human-link-to-a-ramani-model/task.md` depends on 636-002, and `kanban/to-do/636-006-port-feedback-item-to-a-ramani-model/task.md` depends on 636-002 and 636-005. 636-001, 636-002, 636-004, and 636-005 have no depends-on edge.

### Review round 1

General, effort 2. Fix pass 2 addressed M1–M3:

- M1 fixed. `skills/tw-aggregate-pattern` "Refused vs. not expressible" splits reader errors (TWE021: abstract class, generalization, Pre/Post/guarded, single-valued owned part, many-valued attribute, optional or derived «ValueObject» attribute) from facets with no profile tag (index, default, enum storage, value-object key, constructor visibility), which compile clean and are proved by asserting generated mapping and constructor. 636-002 and 636-005 carry the split into their requirements, tests, and checklists (edited on this branch after merging origin/master, where the children were published).
- M2 fixed. `feedback-attachment-domain.cs` Design no longer calls `Invariants` the save-time half or FeedbackItem immutable. It names the Create checks, `TryLinkAsync` and `UnlinkAllAsync` as conditional `ExecuteUpdateAsync` statements, and that the guard never validates an attachment, AddAsync included. Validator removal stays with 636-004, whose spec already checks AddAsync and the link/unlink paths.
- M3 fixed. `rfc/rfc.md` tally labels Codex, Grok, and Antigravity's decision 7 votes 7D with their qualifications. Resolution 7 says which variant each reviewer proposed and what the author resolved. Ballots unchanged; the other tally cells match their ballot labels.

Original record: disposition pending a fix pass for M1–M3. Three open suggestions, zero bugs or nits, zero fixed or wontfix. See [framework](review/review-framework.md) and [merged findings](review/round-1/merged.md). No goal misread. Validation reviewed from the record.

### Review round 2

General, effort 3. Disposition pending a fix pass for M4 and M5. Three suggestions fixed, one suggestion and one nit open, zero bugs and zero wontfix. The original task and restatement agree. Reviewed the recorded validation without rerunning gates. See [framework](review/review-framework.md), [general review](review/round-2/general.md) and [merged findings](review/round-2/merged.md).

### Review round 2 fix pass

- M4 fixed. `feedback-attachment-domain.cs` Design drops the claim that Link and Unlink state the store's conditions. It says the store calls neither, Link has no caller identity so the owner check lives only in `TryLinkAsync`'s Where clause, and Link's empty item id check has no store counterpart. 636-004's Proof now requires a wrong-owner rejection through `TryLinkAsync` and an empty item id rejection through `Link`, tested separately.
- M5 fixed. 636-002 and 636-005 point their skill step at "Refused vs. not expressible", name which facets leave *Not expressible* and which leave *Refused* (636-002: index and default out of not expressible, jsonb string list out of the many-valued refusal; 636-005: enum storage, subset key, and constructor visibility out of not expressible, optional or derived «ValueObject» attribute out of refused), and require checking both lists against the child's generated-output and TWE021 tests. Their checklist line names the section.

### Review round 3

Clean after three rounds. General review at effort 1 confirmed M4 and M5. Final counts are four suggestions and one nit fixed, zero bugs, zero open and zero wontfix. No escalations. See [framework](review/review-framework.md), [merged findings](review/round-3/merged.md) and [disposition](review/disposition.md).

### Review round 4

Clean after four rounds. General review at effort 1 found no new issues in the kitchen updates. Four suggestions and one nit fixed, zero bugs, zero open and zero wontfix. No escalations. The [general review](review/round-4/general.md) now opens with the labeled scope requested after the round 3 park. See the [framework](review/review-framework.md), [merged findings](review/round-4/merged.md) and [disposition](review/disposition.md).

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Blocked — open M4, M5
- Round 4: Done
## Blocked

2026-12-18: review verdict refused: Done with no roster findings. Round folder: /home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-architecture/task-636-model-the-remaining-entities-with-ramani/kanban/in-progress/636-model-the-remaining-entities-with-ramani/review/round-3. Oracle log: /home/steve/.timewarp/ganda/walks/TimeWarpEngineering/timewarp-architecture/636/20261218t041515z/oracle-review-3-round-3-20261218t043915275z.log.
