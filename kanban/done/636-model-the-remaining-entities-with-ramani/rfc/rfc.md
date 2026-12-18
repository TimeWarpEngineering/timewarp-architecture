# RFC: which remaining entities become Ramani models

**Status:** decisions resolved and folded in. This file is the debate record, not the rule. `skills/tw-aggregate-pattern` and the Design regions are the authority.

**Host:** task 636. Fold-in stays on this id. No apply-resolutions task.

**Out of scope:** changing behavior. Domain behavior stays hand-written (the skill: "The domain is never generated from contracts"). A port keeps the schema the same, or ships the migration it needs and says why. `DataProtectionKey` stays ASP.NET's type.

## Why this exists

Role is the only model-sourced aggregate (`source/container-apps/web/features/admin/roles/roles-model.cs`, golden `goldens/domain-model/roles/`). Steven (2026-12-18) wants every entity modelled the same way, with structure generated. This RFC settles what "every" includes, what the generators must learn first, and how the work splits. The children write the code.

## Inventory re-check (2026-12-18, this worktree)

Counted: production classes deriving `Entity<>`, plus `DbSet<>` on `PostgresDbContext`. Test fixtures and in-memory feature state are not in the count.

`Entity<>` in product code, eight types. Role is already model-sourced. The other seven are hand-written:

| Entity | Path | Kind today |
|---|---|---|
| Role | `source/container-apps/web/features/admin/roles/role-domain.cs` (partial) + `roles-model.cs` | aggregate root, model-sourced |
| Profile | `source/container-apps/web/features/profile/profile-domain.cs` | aggregate root; skill's hand-written exemplar |
| FeedbackItem | `source/container-apps/web/features/feedback/feedback-item-domain.cs` | aggregate root |
| FeedbackAttachment | `source/container-apps/web/features/feedback/feedback-attachment-domain.cs` | entity, not a root |
| AgentHumanLink | `source/container-apps/web/features/agent-links/agent-human-link-domain.cs` | aggregate root |
| Principal | `source/libraries/timewarp-identity/principals/principal.cs` | entity, not a root |
| Credential | `source/libraries/timewarp-identity/credentials/credential.cs` | entity, not a root |
| SiteSettings | `source/libraries/timewarp-identity/settings/site-settings.cs` | entity, not a root |

`DbSet<>` in `source/container-apps/web/platform/postgres/postgres-db-context-infrastructure.cs` (lines 71–89): the eight above, plus nine persistence rows with no domain class, plus `DataProtectionKey` (out).

| Row | Path | Writer, from its Design |
|---|---|---|
| PrincipalRoleAssignment | `source/container-apps/web/features/admin/principals/principal-role-assignment-infrastructure.cs` | host join row, composite key, no navigation, no FK |
| PrincipalAgentScopeGrant | `source/container-apps/web/platform/authorization/principal-agent-scope-grant-infrastructure.cs` | same shape as the role assignment |
| ProfileAvatar | `source/container-apps/web/features/profile/profile-avatar-infrastructure.cs` | 1:1 payload; bytes stay off the profile query |
| FeedbackAttachmentBytes | `source/container-apps/web/features/feedback/feedback-attachment-bytes-infrastructure.cs` | blob port; no FK; upload writes bytes before the metadata row |
| CreditBalance | `source/container-apps/web/platform/postgres/credit-balance-infrastructure.cs` | SQL upsert / conditional update; EF does not SaveChanges it |
| CreditDebit | `source/container-apps/web/platform/postgres/credit-debit-infrastructure.cs` | same ledger; operation id is the key |
| CreditReceipt | `source/container-apps/web/platform/postgres/credit-receipt-infrastructure.cs` | same ledger; receipt id is the key |
| ConsumedPaymentReference | `source/container-apps/web/platform/postgres/consumed-payment-reference-infrastructure.cs` | insert once, then read; never updated |
| ProtectedSecret | `source/container-apps/web/platform/postgres/protected-secret-infrastructure.cs` | store is the only writer; ciphertext |

The card's lists match this tree. No eighth hand-written `Entity<>`. No tenth persistence row.

## Evidence matrix

| Claim | Path | What it shows |
|---|---|---|
| Generators emit structure, not rules | `skills/tw-aggregate-pattern/SKILL.md` "Model-sourced aggregate"; `roles-model.cs` Design | Create, operation bodies, Invariants stay hand-written. Plain operations may be declared so the generator emits `partial` signatures. |
| First cut refuses what it cannot emit | `source/analyzers/timewarp-architecture-analyzers/generators/domain-model-reader.cs` Design; `domain-class-reader.cs` | One class stereotype; no abstract; no generalization; no Pre/Post/Guarded; attributes only `1` or `0..1`; exactly one «Id» named Id of a `[TypedId]`; value objects have no optional attribute and no derived attribute (every stored attribute is part of the owned key); compositions are many-valued owned value objects with a non-navigable part end. Anything else is TWE021. |
| EF config is generated only for «AggregateRoot» | `entity-type-configuration-emitter.cs` Design, "A plain «Entity» gets no configuration in the first cut." | A non-root «Entity» would get a structural partial and no mapping. |
| Mapping the emitter actually writes | `entity-type-configuration-emitter.cs` `EmitConfiguration` / `Facets` | ToTable, HasKey(Id), TypedId conversion, HasMaxLength, HasPrecision, IsRequired for a required reference type, Ignore on derived, OwnsMany keyed by owner id plus every value attribute, Version property-access pin. No index, no default, no check constraint, no `HasConversion<string>` for enums, no column type, no value converter, no shadow property, no filtered unique index. |
| TypedId properties other than Id already convert | `postgres-db-context-infrastructure.cs` `OnConfigureConventions` → `ConfigureTypedIdConventions` | A port does not need a per-property converter for `PrincipalId` and the other `[TypedId]`s. |
| Profile's mapping is inside that emitter | `profile-entity-type-configuration-infrastructure.cs` | Table `profiles` / schema `profiles`. Strings, one optional email, bool, max lengths 100 and 254, no index (task 328). Version pin matches the emitter. |
| Profile's constructor is narrower than its stored attributes | `profile-domain.cs` private constructor | `(id, displayName, language, region, theme)`. Email and Notifications are set later. The generator's constructor takes every stored attribute. That changes the constructor the port's `Create` calls. It is not, by itself, a column change. `has-pending-model-changes` is the proof. |
| MaxLength constant names | `domain-model-emitter.cs` `MaxLengthConstant` | One max-length on a value object is `MaxLength`. Every other case is `<Attribute>MaxLength`. Profile's `MaxDisplayNameLength` / `MaxEmailLength` would be emitted as `DisplayNameMaxLength` / `EmailMaxLength`. Schema numbers stay 100 and 254. Call sites update. Contracts already duplicate the literals. |
| Feedback stores enums as text | `feedback-item-entity-type-configuration-infrastructure.cs` | `HasConversion<string>().HasMaxLength(32)` on kind, status, severity, and the activity's enum fields. Severity has `HasDefaultValue(Unset)`. Indexes on owner, last activity, and `(status, filedAt)`. |
| Activity is not a Role-shaped value object | `feedback-activity-domain.cs`; the OwnsMany block in the item configuration | Key is `(FeedbackItemId, Sequence)` only. Body and the from/to enums are nullable. `IsVisibleToFiler` and `ViaLinkedAgent` are derived. The reader refuses optional and derived value-object attributes, and the emitter keys by every attribute. |
| AgentHumanLink stores a string list as jsonb | `agent-human-link-entity-type-configuration-infrastructure.cs` | `GrantedPermissionIds` is jsonb with a converter, comparer, and default `'[]'`. `GrantsAllPermissions` has `HasDefaultValue(false)`. Unique filtered index on `(AgentPrincipalId, HumanPrincipalId)`. Status is an int enum (no string conversion). |
| Identity types must not take the aggregate Version bump | `skills/tw-aggregate-pattern/SKILL.md` "Store port vs direct DbContext"; `aggregate-version-convention.cs` Design; `principal.cs` Design | Principal and Credential are not `IAggregateRoot`. The store advances `Version`. `AggregateVersionConvention` configures Version only for `IAggregateRoot`, so the host mapping sets `.IsConcurrencyToken()` itself. Making them roots would double-bump. SiteSettings is the same shape: not a root, and its configuration calls `.IsConcurrencyToken()` (`site-settings-entity-type-configuration-infrastructure.cs`). |
| The library is EF-free and cannot see the profile | `source/libraries/timewarp-identity/timewarp-identity.csproj` | Packable `TimeWarp.Identity`. References foundation-domain, the attributes package, and the generators as analyzers (`PrivateAssets` in package mode). No EF reference. InternalsVisibleTo the host stores. `DomainProfile` is `internal` in `source/container-apps/web/platform/domain-model/domain-profile-model.cs`, compiled into web-domain and web-infrastructure. The library cannot reference the web app. |
| Package consumers get a compiled assembly | `Directory.Packages.props` ("TimeWarp.Identity has been published since 2.0.0-beta.6"); the csproj `PackageId` | Consumers reference the DLL. They do not compile the model. A generator that runs at pack time does not add a Ramani dependency to them, because the generators reference is already private. Opting the types into `IAggregateRoot` would change save behavior for any host on `AggregateDbContext`. |
| Credential's mapping is outside the emitter | `credential-entity-type-configuration-infrastructure.cs` | `bytea` with field access on copies, shadow properties for registration, unique index on `(CredentialType, Handle)`, ignored derived members. |
| Ledger rows are SQL, not SaveChanges | credit and consumed-payment Design regions, cited above | A ledger aggregate loaded and saved through `SaveChanges` would replace the single-statement upsert. That is a behavior change. |
| Role already records the principal_roles non-FK | `roles-model.cs` Design | `identity.principal_roles` has no FK to `identity.roles`. The assignment row is owned by the principals slice. |

## Objective bugs

These are fixed by the child that owns the type. They are not votes, and this task does not change the code.

1. **FeedbackAttachment's save-time validator never runs.** `feedback-attachment-domain.cs` declares `private sealed class Invariants`. The type does not implement `IAggregateRoot`. `DomainInvariantsGuard` runs only for changed `IAggregateRoot` entries (`source/foundation/foundation-infrastructure/persistence/aggregate-db-context.cs`). The class is dead. Decision 5 chooses where those rules live. The child that ports the attachment deletes the dead class or makes it run. It does not leave it dead.

No other inventory row is a bug. Identity staying off `IAggregateRoot` is deliberate (the Version comment in `principal.cs` and `credential.cs`). The nine rows say "Not an aggregate" on purpose.

## What the generators already cover

Enough for a scalar aggregate like Profile: required and optional strings, bool, DateTimeOffset, int, decimal precision, an existing enum stored as EF's default int, `[TypedId]` attributes via the host convention, derived root members, plain operations whose parameters are `1`, `0..1`, or many (`IEnumerable<T>`), and many-valued owned value objects whose every attribute is required and part of the key (Role).

Not enough, until a generator task says so: indexes (unique or filtered), column defaults, jsonb / primitive collections, enum-as-string, a value object with optional or derived members or a key that is a subset of its attributes, `bytea` field access, shadow properties, check constraints, OwnsOne, and EF configuration for a non-root «Entity».

## Decisions

### 1. Hand-written exemplar

Profile is the skill's copy-this type (`tw-aggregate-pattern` "Exemplar"). Its stored shape is scalars the emitter already writes.

- **1A.** Profile moves to a model. The skill stops pointing at a product type as the hand-written thing to copy. Role stays the model-sourced golden. The lesson for behavior is the hand-written partial next to a model (`Create`, mutations, `Invariants`). A future aggregate the generators refuse (TWE021) stays hand-written until the gap it needs exists, and the exception is named on that type. The standing exceptions are decision 2 and the plain rows, not a second golden.
- **1B.** Profile stays hand-written forever, as the teaching exemplar. Later aggregates are model-sourced. The skill keeps both goldens.
- **1C.** Profile moves to a model, and a small fixture under the analyzer tests becomes the hand-written teaching copy. Product code has no hand-written aggregate.

**Trade-off.** 1B keeps a live reading path and leaves one aggregate off the goal. 1C adds a fixture nobody maintains against the real pattern. 1A uses Role, which is already the golden, and states the refusal rule in the skill.

**Author lean:** 1A.

### 2. The identity library

Principal, Credential, and SiteSettings are the public surface of packable `TimeWarp.Identity`. Their EF mappings live in the web host. The library has no EF reference. The domain profile is internal to the web compilations.

- **2A.** Keep all three hand-written. Do not move `DomainProfile` in this program. Do not implement `IAggregateRoot` on them. Package consumers see the same types and take no Ramani reference. A later task may reopen this only when three things are true together: the profile lives in a package the library can reference, the domain generator can run inside the library, and the host EF generator can see the same model without the library referencing EF and without `AggregateDbContext` incrementing `Version`.
- **2B.** Move `DomainProfile` to a shared package now, enable the domain generator in the library, and generate structure only. Leave EF mappings hand-written in the host. Still do not implement `IAggregateRoot`.
- **2C.** Same as 2B, and implement `IAggregateRoot` so the nested `Invariants` analyzer applies.

**Trade-off.** 2C changes save behavior (double-bump) and is out of scope. 2B is real packaging work, and the shapes still do not fit the first cut (Credential's `bytea` and shadow properties, SiteSettings jsonb and defaults). Generating structure the mapping cannot follow leaves two sources of truth. 2A records the exception where the constraint is.

**Author lean:** 2A. Consumers are unaffected because the assembly they reference does not change.

### 3. Persistence-only rows

Rule to vote, then the nine applications.

**Rule R.** A row stays a plain row, outside the domain model, when any of these holds:

- Its writer is not the aggregate `SaveChanges` path (raw SQL, an insert-once store, a set-replace store).
- It exists so a payload is not loaded with the aggregate (avatar bytes, attachment bytes).
- It is a host join with no behavior, deliberately not a navigation of a packaged entity, and the current design refuses a foreign key.

A row becomes part of an aggregate only when the root's in-memory invariants cover it and EF should load it with the root. Pulling a row in must not change the write path or the schema. If the generator cannot say the current schema, the row stays plain until a gap task exists, and this program does not schedule that gap (decision 6).

| Row | Lean under R |
|---|---|
| PrincipalRoleAssignment | stay plain |
| PrincipalAgentScopeGrant | stay plain |
| ProfileAvatar | stay plain |
| FeedbackAttachmentBytes | stay plain |
| ProtectedSecret | stay plain |
| CreditBalance, CreditDebit, CreditReceipt | stay plain (decision 4) |
| ConsumedPaymentReference | stay plain (decision 4) |

- **3A.** Adopt R. All nine stay plain. No child port for them.
- **3B.** Adopt R, but pull ProfileAvatar in as OwnsOne of Profile, and schedule OwnsOne plus `bytea` before that port.
- **3C.** Pull the two principal joins in as owned collections of Principal. That requires decision 2 to model Principal, plus a schema change (navigations, and the non-FK the Role model documents).

**Trade-off.** 3B fights the avatar's reason for a separate row. 3C moves host authorization into the package boundary and drops a documented non-FK. 3A matches the writers that exist.

**Author lean:** 3A.

### 4. Credits and payments

`CreditBalance`, `CreditDebit`, `CreditReceipt`, `ConsumedPaymentReference`.

- **4A.** Plain rows. One ledger store (`EfCreditLedger`, `EfPaymentReferenceStore`), not an aggregate. The four types stay as they are.
- **4B.** One `CreditLedger` aggregate owning balance, debits, and receipts, with the consumed-reference row either inside it or beside it. The port replaces the SQL upsert with load, mutate, `SaveChanges`.
- **4C.** Three aggregates (balance, receipt, debit) plus the consumed-reference row left plain.

**Trade-off.** 4B and 4C change the write path. The balance row has a check constraint and the keys are a principal id, a receipt id, and an operation id, not `Entity<TId>` identities. That is a behavior change, which this program does not take.

**Author lean:** 4A, which is the credit rows of 3A.

### 5. FeedbackAttachment

The attachment is created before a feedback item exists, linked once, and unlinked only to undo a failed filing. Its table is independent, with a nullable `FeedbackItemId`. It is not owned.

- **5A.** Its own aggregate. The port makes it `IAggregateRoot` and a Ramani «AggregateRoot», keeps the table and the nullable id, and moves the existing rules onto the root so bug 1 is fixed by the validator actually running. Not a child of FeedbackItem.
- **5B.** Owned child of FeedbackItem. The upload-before-file lifecycle and the separate table change. The dead validator's rules move onto FeedbackItem.
- **5C.** Leave it a non-root entity. Delete the dead `Invariants` class (bug 1) and do not model it, because the emitter writes no EF config for «Entity».

**Trade-off.** 5B changes schema and lifecycle. 5C leaves an `Entity<>` hand-written, against the goal, to avoid a generator gap that 5A does not need (indexes are the gap, and decision 6 schedules indexes for the other ports anyway). 5A keeps the schema.

**Author lean:** 5A.

### 6. Generator gaps

Scheduled only when a port in decision 7 needs them. Known refusals that no scheduled port needs stay documented and unscheduled.

| Id | Gap | Evidence a schema-identical port needs it | Ports that need it |
|---|---|---|---|
| G1 | Indexes, including unique and filtered | AgentHumanLink unique filtered index; FeedbackItem's three indexes; FeedbackAttachment's indexes on owner and item | AgentHumanLink, FeedbackItem, FeedbackAttachment |
| G2 | `HasDefaultValue` / `HasDefaultValueSql` | `GrantsAllPermissions` default false; jsonb `'[]'`; FeedbackSeverity default Unset | AgentHumanLink, FeedbackItem |
| G3 | A many-valued attribute stored as jsonb with a named converter and comparer | `GrantedPermissionIds` | AgentHumanLink |
| G4 | Enum stored as string with a max length | Feedback's `HasConversion<string>().HasMaxLength(32)` | FeedbackItem (root and activity) |
| G5 | Owned value object whose key is a subset, with optional attributes and derived members | FeedbackActivity | FeedbackItem |

Profile needs none of these. Its bool `.IsRequired()` is redundant with EF's value-type convention; the Profile child proves `dotnet ef migrations has-pending-model-changes` clean and only then treats a diff as a gap.

Unscheduled, because no port in decision 7 needs them if 2A, 3A, and 4A hold: `bytea` field access, shadow properties, check constraints, OwnsOne, EF config for a non-root «Entity», operations that take or return a model class (behavior stays off the model; Role declares operations only to emit signatures).

- **6A.** Schedule G1–G5 as generator work before the ports that need them. Leave the unscheduled list in the skill as refusals.
- **6B.** Schedule G1–G5 plus the unscheduled list, so identity and the plain rows can be modelled later without another RFC.
- **6C.** No generator work. Ports hand-write the extra mapping statements beside the generated configuration. The emitter writes a complete `Configure` method, not a partial, so this means a second configuration or editing generated code.

**Trade-off.** 6C splits the mapping source, which is the thing the golden exists to prevent. 6B builds stereotypes nothing in this program uses. 6A pays for a gap when a real port needs it.

**Author lean:** 6A.

### 7. Breakdown and order

Simple aggregate first. The aggregate with the most gaps last. One child per port and per generator step, not one child per entity that stays hand-written.

- **7A.** Six children, in this order:
  1. Port Profile to a model. No generator dependency. Proves a scalar model, the constructor that includes every stored attribute, and the max-length constant names.
  2. Generator task for G1, G2, and G3 (indexes, defaults, jsonb collection). Depends on nothing in this list. May proceed beside 1.
  3. Port AgentHumanLink. Depends on 2.
  4. Port FeedbackAttachment as its own aggregate (5A). Depends on 2 for indexes. May proceed beside 3.
  5. Generator task for G4 and G5 (enum-as-string, activity-shaped value object). Depends on nothing in this list. May proceed beside 1 and 2.
  6. Port FeedbackItem. Depends on 2 and 5.
- **7B.** One child per aggregate, and each child extends the generator itself as it goes. No separate generator tasks.
- **7C.** FeedbackItem first, because it has the most gaps, so the generator is finished before the easy ports.

**Trade-off.** 7B hides a generator change inside an aggregate port and makes review of the stereotype harder. 7C blocks the proof that the current generator is enough for Profile. 7A lets Profile land on the generator as it stands, and lets the two generator tasks proceed without waiting for it.

**Author lean:** 7A. Children are Definition of Ready under task 636. Identity and the nine rows get no port child.

## Reviewer opinions

Pasted verbatim. The author's lean is not a ballot. Grok's first consult stopped at max turns and cast no vote. The retry below is the ballot.

### Codex / gpt-6.3-astra — 2026-12-18

Model line from the consult: `codex / openai / gpt-6.3-astra`. Session `01a2871e-1a17-7b22-8410-15b67e7278a2`.

**Overall:** Approve the incremental approach with revisions to preserve attachment behavior and cover its existing foreign key.

**Decision 1 (exemplar):** 1A — Profile fits the scalar emitter. Role teaches generated structure alongside hand-written behavior. Document exceptions against specific generator refusals.

**Decision 2 (identity library):** 2A — Preserve the EF-free package boundary and store-controlled Version semantics. Revisit generation when the profile is independently consumable.

**Decision 3 (plain rows):** 3A — All nine have independent persistence responsibilities. Define the distinction by aggregate ownership, since several stores already call SaveChangesAsync independently.

**Decision 4 (credits):** 4A — Preserve atomic SQL balance updates, operation deduplication and independent payment-reference consumption.

**Decision 5 (attachment):** 5D — Generate a non-root «Entity» structural partial, retain its existing EF configuration and remove the dead validator. Root promotion changes concurrency semantics, while ExecuteUpdateAsync still bypasses save-time validation.

**Decision 6 (generator gaps):** 6A — G1–G5 serve concrete remaining ports under 5D. Defer non-root mapping generation until it can express the existing relationship.

**Decision 7 (breakdown):** 7D — Adopt 7A with the attachment port independent of G1–G3 under 5D. Require migration-diff checks and existing behavioral tests for each port.

**Anything the author missed:** `feedback-attachment-entity-type-configuration-infrastructure.cs:40–43` configures an optional foreign key to FeedbackItem with cascade deletion. The emitter cannot reproduce that relationship with G1–G5. `ef-feedback-attachment-store-infrastructure.cs:86–97` performs conditional bulk link/unlink updates outside the aggregate save pipeline. Profile’s avatar mapping also references `ProfileEntityTypeConfiguration.SchemaName`, which the Profile port must preserve or replace.

### grok / grok-4.7 — 2026-12-18

Model line from the consult: `grok / xai / grok-4.7`.

**Overall:** Accept 1A–4A and 6A. Reject 5A and 7A's attachment port.
**Decision 1 (exemplar):** 1A — Profile is scalars the emitter already writes. Keeping `SchemaName` still satisfies ProfileAvatar. Role stays the golden. A future refusal stays hand-written until its gap exists.
**Decision 2 (identity library):** 2A — These types must not become `IAggregateRoot` (Version bump). The library cannot see `DomainProfile` and must not reference EF. Consumers keep the same assembly.
**Decision 3 (plain rows):** 3A — Rule R matches the writers. `SchemaName` means the avatar stays a separate row. OwnsOne and the principal joins stay unscheduled.
**Decision 4 (credits):** 4A — Load plus `SaveChanges` would replace the SQL upsert. That is a behavior change, and the keys are not `Entity<>` identities.
**Decision 5 (attachment):** 5D — No model and no `IAggregateRoot`. Delete the dead `Invariants` only. 5A fails the given facts: a second root in `Features.Feedback` is TWA0043, so the build fails and the agreement checks do not run; a root makes Version a concurrency token, and today it is mapped and is not one; the emitter does not write `HasOne` / `WithMany` / `OnDelete(Cascade)`, so a generated root mapping drops that relationship; link and unlink use `ExecuteUpdateAsync`, so invariants still do not run.
**Decision 6 (generator gaps):** 6A — G1–G5 still precede AgentHumanLink and FeedbackItem. Drop FeedbackAttachment from G1's ports. G5 must emit a private constructor, or the FeedbackItem port must record that FeedbackActivity's constructor becomes public.
**Decision 7 (breakdown):** 7D — 7A without the attachment port: Profile; G1–G3; AgentHumanLink; G4–G5; FeedbackItem. One extra child only deletes the dead `Invariants` class and depends on no generator. Identity and the nine rows get no port.
**Anything the author missed:** Bug 1 is not fixed by becoming a root, because link and unlink never call `SaveChanges`. 5A also changes Version and drops cascade. The value-object emitter's public constructor is outside G5. `SchemaName` does not block the Profile port.

### Antigravity / Gemini 4 Neon (High) — 2026-12-18

Model line from the consult: `antigravity / google / gemini-4-neon-high`.

**Overall:** Agree with 1A–4A, but reject 5A because making `FeedbackAttachment` an `IAggregateRoot` triggers `TWA0043` and drops its cascade FK.
**Decision 1 (exemplar):** 1A — `Profile` fits the current generator; Role plus hand-written partials teach the pattern without keeping a live exception or drifting test fixture.
**Decision 2 (identity library):** 2A — `TimeWarp.Identity` is EF-free, `DomainProfile` is `internal` (CA1034), and host mappings (`bytea`, shadow props, jsonb) would split the source of truth.
**Decision 3 (plain rows):** 3A — Rule R matches actual write paths and query-isolation boundaries; pulling in payloads or non-FK joins fights existing designs.
**Decision 4 (credits):** 4A — Single-statement SQL upserts and debits are deliberate concurrency behavior; `SaveChanges` aggregates violate the no-behavior-change scope.
**Decision 5 (attachment):** 5D — Model `FeedbackAttachment` as a non-root `«Entity»` and delete its dead `Invariants`. 5A fires `TWA0043` (two roots in `Features.Feedback` sharing `Group = "feedback"`), and `EfFeedbackAttachmentStore` mutates links via `ExecuteUpdateAsync` anyway.
**Decision 6 (generator gaps):** 6D — 6A's pay-as-you-go scope plus G6 (`«Entity»` EF config and FK/`OnDelete(Cascade)` for `FeedbackAttachment`) and private-ctor support in G5 for `FeedbackActivity`.
**Decision 7 (breakdown):** 7D — 7A's Profile-first split and separate generator tasks, adding G6 to step 2 so step 4 ports `FeedbackAttachment` as `«Entity»` with its cascade FK intact.
**Anything the author missed:** (1) `FeedbackAttachmentEntityTypeConfiguration` has a cascade FK (`HasOne<FeedbackItem>().WithMany().HasForeignKey(FeedbackItemId).OnDelete(DeleteBehavior.Cascade)`), so G1 alone breaks schema parity; (2) a second `IAggregateRoot` in `Features.Feedback.Domain` triggers `TWA0043` across `Group = "feedback"`; (3) `FeedbackActivity` uses a `private` constructor and `internal` factories, whereas `EmitValueObject` emits a `public` record constructor.

### codex / gpt-6.3-astra (adversarial) — 2026-12-18

Model line from the consult: `codex / openai / gpt-6.3-astra`. Told to break the unanimous leans.

**Overall:** Reject 2A and 5A. The RFC conflates generating domain structure with generating EF mappings.

**Decision 1 (exemplar):** 1A holds. Role already teaches the separation of generated structure and handwritten behavior.

**Decision 2 (identity library):** 2B. `entity-type-configuration-emitter.cs` explicitly excludes «Entity» from EF generation. Consequently, Credential’s shadow properties and SiteSettings’ JSON mapping cannot justify excluding their domain structure. Share the profile, preserve handwritten host mappings and store-managed Version, and verify the packaged public API and dependency graph. Schedule genuine structural gaps separately. The third reopening condition in 2A is unnecessary.

**Decision 3 (plain rows):** 3A holds for all nine. Restrict Rule R to persistence-only rows. A non-SaveChanges writer alone cannot disqualify an existing domain entity.

**Decision 4 (credits):** 4A holds. Replacing conditional SQL updates would change concurrency behavior.

**Decision 5 (attachment):** 5D. Generate a non-root «Entity» structural partial, retain handwritten EF configuration including cascade FK and non-concurrent Version, and delete dead Invariants. `ExecuteUpdateAsync` bypasses save-time validation anyway. 5A also violates TWA0043.

**Decision 6 (generator gaps):** Modified 6A. Remove attachment from G1. Extend G5 to preserve FeedbackActivity’s private constructor. `domain-model-emitter.cs` currently exposes a public construction path that bypasses factory restrictions. Inventory identity structural gaps independently of EF capabilities.

**Decision 7 (breakdown):** Modified 7A. Attachment proceeds independently. Add shared-profile work followed by identity ports, gated on structural compatibility and package tests.

**Anything the author missed:** `has-pending-model-changes` cannot establish constructor accessibility, public API compatibility, or save-time Version semantics. Require separate regression checks for each.

## Claim re-check

Counted before the tally. A claim that failed this check is marked and does not carry the decision.

| Claim | Result |
|---|---|
| Cascade FK on the attachment | Holds. `feedback-attachment-entity-type-configuration-infrastructure.cs` lines 40–43: `HasOne<FeedbackItem>().WithMany().HasForeignKey(...).OnDelete(DeleteBehavior.Cascade)`. The configuration Design says Version is mapped and is not a concurrency token. |
| Bulk link bypasses SaveChanges | Holds. `ef-feedback-attachment-store-infrastructure.cs` lines 86 and 97 call `ExecuteUpdateAsync`. |
| Second root trips TWA0043 | Holds. `contract-agreement-analyzer.cs`: a group whose operations sit in two roots' slice namespaces is TWA0043 and then gets no agreement check. Attachment and item operations both use `Group = "feedback"` under `Features.Feedback`. The diagnostic is a warning, and this repo builds warnings as errors. |
| Value-object constructor is public | Holds. `domain-model-emitter.cs` `EmitValueObject` writes `public <Name>(...)`. `feedback-activity-domain.cs` constructor is `private`, with `internal` factories. |
| «Entity» gets structure and no EF config | Holds. `domain-model-emitter.cs` emits a structural partial without `IAggregateRoot` when the kind is not AggregateRoot. `entity-type-configuration-emitter.cs` skips every class that is not «AggregateRoot». |
| Profile `SchemaName` | Holds as a port constraint, not a blocker. `profile-avatar-entity-type-configuration-infrastructure.cs` passes `ProfileEntityTypeConfiguration.SchemaName`. The emitter already writes `public const string SchemaName` when Schema is set. The Profile port keeps that constant. |
| Grok's "SchemaName means the avatar stays a separate row" | Not counted. `SchemaName` is a constant the avatar configuration reads. It is not the reason the avatar stays plain. Rule R is. |

## Tally

| # | Topic | Codex | Grok | Agy | Adversarial | Status |
|---|-------|-------|------|-----|-------------|--------|
| 1 | exemplar | 1A | 1A | 1A | 1A | 4–0, 1A |
| 2 | identity library | 2A | 2A | 2A | 2B | dissent, resolved 2A |
| 3 | plain rows | 3A | 3A | 3A | 3A | 4–0, 3A, Rule R narrowed |
| 4 | credits | 4A | 4A | 4A | 4A | 4–0, 4A |
| 5 | attachment | 5D model «Entity», keep EF | 5D do not model | 5D model «Entity» plus generated FK | 5D model «Entity», keep EF | dissent, resolved codex 5D |
| 6 | generator gaps | 6A, defer entity mapping | 6A, drop attachment from G1, private ctor on G5 | 6D adds G6 | 6A as grok stated it | dissent, resolved 6A refined |
| 7 | breakdown | 7D, 7A with attachment not waiting on G1 | 7D, 7A with no attachment port, separate delete | 7D, 7A plus G6 | 7A plus an identity profile move | dissent, resolved 7A refined |

## Resolutions

### 1. Exemplar — 1A

Unanimous. Profile's structure moves to a model. Role stays the model-sourced golden. Behavior stays in the hand-written partial. A shape the generators refuse stays hand-written, named on that type. The standing exceptions are the identity library and the plain rows.

### 2. Identity library — 2A

The adversarial vote for 2B is right about one distinction and wrong about the consequence. EF mapping gaps are not a reason to skip domain structure: «Entity» already generates a structural partial and no configuration, and the host mappings can stay. That does not make Credential or SiteSettings generatable. `Credential.Handle` and `PublicMaterial` are copy-on-get `byte[]` (`credential.cs`). The emitter writes `{ get; private set; }`, which changes the package surface. `SiteSettings.EntraAcceptedTenants` is `IReadOnlyList<EntraAcceptedTenant>`, and the reader refuses a multi-valued attribute. G3, a string list for AgentHumanLink, does not cover that. Principal's stored scalars would fit, and modelling only Principal means moving `DomainProfile` out of the web compilations (it is `internal` there because a public profile fails CA1034) for one of three types. Consumers of the compiled package gain nothing from that move and must not gain a Ramani reference. The three library types stay hand-written and stay off `IAggregateRoot`, because the store owns `Version`. A later task can reopen a single type when the generator emits that type's member shape and the profile is visible to the library without a public nested stereotype. The "host EF generator must see the model" condition from the original 2A is dropped.

### 3. Plain rows — 3A

Unanimous that all nine stay plain. Rule R applies to rows that are not already domain entities. A writer that uses `ExecuteUpdate` or raw SQL does not, by itself, push an existing `Entity<>` out of the domain. That is why FeedbackAttachment stays a domain type under decision 5. The nine rows are not domain types. No port child.

### 4. Credits — 4A

Unanimous. The four types stay plain rows under one ledger store. A ledger aggregate would replace the SQL upsert.

### 5. Attachment — 5D (codex)

Not 5A. Making it `IAggregateRoot` trips TWA0043, turns `Version` into a concurrency token, drops the cascade foreign key from a generated root mapping, and still does not run `Invariants` on `ExecuteUpdateAsync`.

Not grok's "do not model". The type is an `Entity<>`, and the domain generator already emits a non-root «Entity» partial. That is the structure source the goal asks for, with no new stereotype.

Not agy's generated foreign key. One optional cascade association, the nullable `FeedbackItemId` converter in that configuration, and a `Version` that must not become a concurrency token are a mapping language for a single type. The hand-written `FeedbackAttachmentEntityTypeConfiguration` stays the source of that relationship.

The port generates the structural partial, keeps the configuration, and deletes the nested `Invariants` class. The class is dead on the bulk path, and there is no save path that should start running it.

### 6. Generator gaps — 6A refined

Schedule G1 (indexes, including unique and filtered), G2 (column defaults), G3 (a many-valued string attribute stored as jsonb with a named converter), G4 (enum stored as string with a max length), and G5 (an owned value object with a subset key, optional attributes, derived members, and a private constructor). FeedbackAttachment is not a consumer of G1. G6, generated EF configuration for a non-root «Entity», is not scheduled. Copy-on-get `byte[]`, shadow properties, check constraints, and OwnsOne are not scheduled.

`has-pending-model-changes` proves the store model. It does not prove constructor accessibility, a package's public members, or whether `Version` is a concurrency token. Each port says which of those it checked.

### 7. Breakdown — 7A refined

Codex, Grok, and Antigravity each voted 7D, a variant of 7A they proposed: Codex has the attachment port wait on no generator, Grok has no attachment port and a separate delete, and Antigravity adds G6. The adversarial ballot voted 7A with an identity profile move. The author resolved 7A refined below: it takes Codex's 7D ordering, keeps the delete inside the attachment port, and adds neither G6 nor an identity move.

Six children. No identity child. No child whose only job is deleting `Invariants`: that delete is part of the attachment port, and that port waits on no generator.

1. Port Profile. No generator dependency. Keeps `SchemaName`.
2. Generator for G1, G2, and G3.
3. Port AgentHumanLink. Depends on 2.
4. Port FeedbackAttachment as «Entity», hand-written configuration kept, dead `Invariants` removed. No generator dependency.
5. Generator for G4 and G5, including the private value-object constructor.
6. Port FeedbackItem. Depends on 2 and 5.

Profile goes first because the current generator can emit it. FeedbackItem goes last because it needs G4 and G5.
