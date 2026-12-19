# Work

## Goal (implementer restatement)

- Goal: model **every** entity with Ramani and generate its structure, not only the ones task 636's ballot chose. "Hand-written" is where they are now, not a rule.
- The library being a separate package is not a reason to keep it hand-written. Making the domain profile and generators usable from `timewarp-identity` is part of the work.
- Gate: this card waits until the 636 children have merged. Then Steven reviews how those ports went and the scope here is settled.
- Requirement 1, identity library: make the domain profile and generators available to `timewarp-identity` (for example, move the profile into a shared package the library and the web app both use). Record the effect on the library's package consumers.
- Requirement 2, generator gaps: list what each remaining type needs that the generators don't emit yet (copy-on-get byte arrays, multi-valued attributes, the store-owned `Version`, and anything else found). Each gap becomes a generator child task, ordered before the ports that need it.
- Requirement 3, plain rows: decide for each of the nine whether it becomes an entity inside an aggregate or a modelled row of its own. None stays outside the model by default.
- Requirement 4: break the work into child tasks with `## Depends on`, like 636.
- Depends on 639.
- Checklist: 636 children merged and Steven's review recorded; profile and generators usable from `timewarp-identity`; gaps listed and filed as children; each plain row placed; port children filed with dependencies.

## Notes

### Status of the gate (2026-12-19)

- 639 is done. All 636 children are in `kanban/done/` (636-001 to 636-007), and 636 is done.
- Steven's review of how the ports went is **not recorded** in `task.md`, the 636 kitchens, or the
  commits that moved this card (`git log origin/master -- 'kanban/*638*'`: only renames since the
  Requirements edit on 2026-12-18). The task says the scope here is settled by that review, so this
  walk parks instead of filing children against an unsettled scope.

### How the 636 ports went (facts for Steven's review)

From each child's `work.md` `## Results`:

- 636-001 Profile: model-sourced structure and EF mapping; behavior hand-written; opt-in column
  setting keeps Email and Notifications out of the private constructor. No migration.
- 636-002 (G1–G3): indexes (ordered, unique, filtered, `FilterMember`), Boolean or SQL defaults,
  required jsonb string lists with a named converter and comparer.
- 636-003 AgentHumanLink: model-sourced; tests cover defaults, `Version` concurrency, filtered
  uniqueness, and the jsonb permission list round trip.
- 636-004 FeedbackAttachment: non-root «Entity» model for structure and length constants; EF
  configuration stays hand-written; unused validator removed.
- 636-005 (G4–G5): enum-as-string with a length, owned-record key selection, private value-object
  constructor, nullable optionals, derived properties as partial declarations.
- 636-006 FeedbackItem: model-sourced aggregate plus owned FeedbackActivity.
- 636-007 (added during the ports): `ReadOnly` facet for get-only constructor-assigned properties,
  found while porting AgentHumanLink. TWE021 when misapplied.

### Draft analysis (input for the scope decision, not a decision)

Identity library reach today:

- `timewarp-identity` already attaches the analyzers project as an analyzer (`timewarp-identity.csproj`),
  so the generators can run there. It does not set `EnableDomainModelGeneration` /
  `EnableEntityTypeConfigurationGeneration`, and has no `TimeWarp.Ramani.Classes` reference.
- `DomainProfile` is `internal abstract` in
  `source/container-apps/web/platform/domain-model/domain-profile-model.cs` and compiles into
  `web-domain` and `web-infrastructure`, so the library cannot see it. That is the single structural
  obstacle.
- The EF configurations for Principal, Credential and SiteSettings live in the web app
  (`source/container-apps/web/features/identity/`, `features/settings/`), not in the library, so a
  library port generates the domain structure and the web app keeps or generates the mapping.
- Package consumers: `TimeWarp.Identity` is packed (`IsPackable=true`). In package mode
  (`UseIdentityPackages=true`) consumers already take the generators package with
  `PrivateAssets=all`. A shared profile would be a compile-only source or package the library and
  the web app both reference; a generated app's pins come from the template pack.

Gaps per type (beyond what 636-002, 636-005 and 636-007 added):

| Type | Gaps |
|---|---|
| Principal | store-owned `Version` (store sets it; `AggregateDbContext` would bump it again), self-reference `MergedIntoPrincipalId`, derived members, not `IAggregateRoot` |
| Credential | copy-on-get `byte[]` via `HasField` + `PropertyAccessMode.Field`; value object `RegisteredWith` flattened to three private scalars; derived `Fingerprint` ignored; store-owned `Version` |
| SiteSettings | store-owned `Version`; jsonb list of value objects (`EntraAcceptedTenants`) with converter, comparer and `'[]'::jsonb` default; singleton id |
| PrincipalRoleAssignment | composite key with no surrogate id; no FK; public setters |
| PrincipalAgentScopeGrant | composite key `{PrincipalId, Scope}`; no FK (Role's `AgentScopeGrant` is a similar value object) |
| ProfileAvatar | 1:1 dependent of Profile with shared PK/FK and cascade; `bytea` payload kept out of ordinary reads; generated configuration for a non-root entity |
| FeedbackAttachmentBytes | string key `StorageKey` paired with FeedbackAttachment, no FK; `bytea` payload |
| CreditBalance | check constraint `CK_credit_balances_Balance_not_negative`; key `PrincipalId`; written by direct SQL |
| CreditDebit / CreditReceipt | string key, index on `PrincipalId`, precision 28,10 |
| ConsumedPaymentReference | string key; stored value derived at `Create`; optional typed id; holds the credit group's `SchemaName` |
| ProtectedSecret | string key with MaxLength; write path restricted to the secret store (a design question, not a facet) |

Candidate placements to put to Steven (not decided): role assignments and scope grants as entities
of a Principal aggregate; ProfileAvatar under Profile and FeedbackAttachmentBytes under
FeedbackAttachment as payload entities; the four credit and payment types as one ledger aggregate
keyed by principal (636 resolution 4 kept them as one ledger store); ProtectedSecret as its own
modelled row.

## Results

No product change: the walk parked at the task's own gate. Task 638 says its scope is settled by Steven's review of how the 636 ports went, and the first checklist item requires that review to be recorded in `task.md`. It is not recorded. This pass wrote the goal restatement, the facts of each 636 port for that review, and a draft gap and placement analysis for the twelve remaining types under `## Notes`. It filed no children and changed no source.

### How to validate

**Smoke**

```bash
sed -n '/^## Notes/,/^## Results/p' kanban/in-progress/638-model-the-identity-entities-and-the-plain-rows-with-ramani/work.md
ganda repo audit --fix
```

**Expect**

- `## Notes` names the missing review, summarizes 636-001 to 636-007, and lists the gaps for all twelve types.
- `ganda repo audit --fix`: pass, 46 passed, 0 failed, 0 warnings; it changed nothing.
- No build or test gate ran: only this kitchen file changed.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 0817be6e-4972-4c14-886a-fefe0b68934b, max-turns 500, Blocked — 2026-12-19T00:56:18Z

## Blocked

2026-12-19: Steven needs to write his review of the 636 ports (636-001 to 636-007) in task 638's task.md and settle the scope, as the task's first checklist item requires. Then re-run `ganda task work 638`.
