# Model the remaining entities with Ramani

## Description

Steven (2026-12-18): we want every entity modelled with Ramani and its structure source generated,
the way Role is (tasks 580, 585, 586, 596; `features/admin/roles/roles-model.cs`, golden under
`goldens/domain-model/roles/`, pattern in `skills/tw-aggregate-pattern` "Model-sourced aggregate").
Today Role is the only one.

This host task runs the **rfc routine** (`tw-rfc-ballot`): an RFC under `rfc/` that settles the open
decisions below by ballot, then fold-in on this same task. The fold-in turns the resolutions into
the skill and Design regions and breaks the port into child tasks of this one. The children do
the code. This task writes no product code.

### Inventory (2026-12-18, origin-home)

Count: classes deriving `Entity<>` plus `DbSet<>` registrations. In-memory-only feature state
isn't counted. The RFC re-checks this list.

Hand-written domain entities (7):

| Entity | Where | Kind |
|---|---|---|
| Profile | `features/profile/profile-domain.cs` | aggregate root; the skill's hand-written exemplar |
| FeedbackItem | `features/feedback/feedback-item-domain.cs` | aggregate root |
| FeedbackAttachment | `features/feedback/feedback-attachment-domain.cs` | entity, not a root |
| AgentHumanLink | `features/agent-links/agent-human-link-domain.cs` | aggregate root (grant fields added in 409) |
| Principal | `libraries/timewarp-identity/principals/principal.cs` | entity |
| Credential | `libraries/timewarp-identity/credentials/credential.cs` | entity |
| SiteSettings | `libraries/timewarp-identity/settings/site-settings.cs` | entity |

Persistence rows with no domain class (9): `PrincipalRoleAssignment`, `PrincipalAgentScopeGrant`,
`ProfileAvatar`, `FeedbackAttachmentBytes`, `CreditBalance`, `CreditDebit`, `CreditReceipt`,
`ConsumedPaymentReference`, `ProtectedSecret`. `DataProtectionKey` is ASP.NET's own and stays out.

## Decisions for the RFC

Each needs options, trade-offs, an author lean, and ballots. The RFC may add decisions it finds.

1. **Hand-written exemplar.** Does Profile move to a model? If every aggregate is model-sourced, what
   does `tw-aggregate-pattern` keep as the hand-written example, if anything, and what is the rule
   for a future aggregate that can't be modelled?
2. **The identity library.** Principal, Credential and SiteSettings live in `timewarp-identity`, a
   packaged library. The domain profile (`platform/domain-model/domain-profile-model.cs`) and the
   generators sit in the web app and `timewarp-architecture-analyzers`. Options include moving the
   profile to a shared package the library references, or keeping the library hand-written. Effect
   on the library's package consumers.
3. **Persistence-only rows.** Which of the 9 become entities inside an aggregate (for example role
   assignments and scope grants under Principal, the avatar under Profile, attachment bytes under
   FeedbackAttachment) and which stay plain rows outside the domain? What's the rule?
4. **Credits and payments.** `CreditBalance`, `CreditDebit`, `CreditReceipt` and
   `ConsumedPaymentReference`: one ledger aggregate, several, or plain rows?
5. **FeedbackAttachment.** Child entity of FeedbackItem, or its own aggregate?
6. **Generator gaps.** For each entity, what its structure needs that the domain profile and
   generators don't support yet (for example a property or relation kind outside what Role uses,
   or value objects). Gaps become generator tasks that come before the ports that need them.
7. **Breakdown and order.** One child task per aggregate or a different split; which goes first
   (a simple one to prove the next generator step, or the one with the most gaps); `## Depends on`
   edges between them.

Out of scope: changing behavior. Domain behavior stays hand-written (skill: "The domain is never
generated from contracts"). A port keeps the schema the same, or ships the migration it needs and
says why.

## Requirements

- RFC at `rfc/rfc.md` with an evidence matrix that has real paths, objective bugs separated from
  decisions, and the numbered decisions above.
- **Ballot roster (Steven 2026-12-18, required, not a minimum).** Each reviewer votes in its own
  session through `ganda advisor consult` with `--task-id 636 --files <path to rfc/rfc.md>`, and the
  author pastes each reply verbatim as that reviewer's ballot:
  - codex, gpt-6.3-astra: `--profile advisor-codex`
  - grok, grok-4.7: `--profile advisor-grok`
  - agy, gemini-4-neon-high: `--profile advisor-antigravity`
  - Adversarial: one more `advisor-codex` consult, told to break any unanimous lean.
  Each ballot names the model that ran (the advisor output prints it). If any of the three can't
  vote (quota, error, timeout), retry once, then stop before the tally and record which one failed
  in `## Session`. Do not tally or fold in with a reviewer missing, and do not substitute another
  model. The author's own lean is not a ballot. Falsifiable claims are re-checked against code
  before they count.
- A tally, and recorded reasoning for every resolution where reviewers disagreed.
- Fold-in: `tw-aggregate-pattern` and the affected Design regions state the resolved rules.
- One child task per resolved unit of work under this task, each with `## Depends on` where order
  matters, written to Definition of Ready.

## Checklist

- [x] `rfc/rfc.md`: inventory re-checked, evidence matrix, decisions 1–7 with leans
- [x] Ballots from codex gpt-6.3-astra, grok-4.7, and agy gemini-4-neon-high, plus adversarial codex; claims re-verified
- [x] Tally and resolutions with reasoning
- [x] Fold-in: skill and Design regions updated
- [x] Child tasks filed with dependencies
- [x] `dev lint-skills` if `skills/` changed; `ganda repo audit`

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-18), from Steven: "we want them modelled", use a collaborative protocol. Launch with `ganda task work 636 --routine rfc`.
- Roster set (2026-12-18), Steven: codex-astra, grok-4.7, and agy-Neon must take part. All three advisor profiles passed a readiness consult the same day.
- Review park (2026-12-18): round 3 was clean (all findings fixed, "No new findings", Done), but the
  host refused it as "Done with no roster findings". `review-round-artifacts.cs`
  `IsSubstantiveFindings` needs one of the phrases "Scope reviewed", "reviewed range", or the word
  "base" in `general.md`, and round 3 wrote the range only as `c11bcc8e0..ee9570a74`. Implement has
  nothing to change. **Reviewer:** start `general.md` with a line `Scope reviewed: <base>..<head>`
  (base = merge base with origin/master) and keep `## Summary` and `## Issues`. Workaround until
  timewarp-ganda 888 makes the verdict structured.
