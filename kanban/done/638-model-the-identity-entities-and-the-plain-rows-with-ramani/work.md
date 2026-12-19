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

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
## Notes

### Gate

Steven's review of the 636 ports is recorded in `task.md` `## Session` (2026-12-19) and the first
checklist item is ticked. The scope is as written: all three identity types and all nine plain rows.

### Requirement 1: the identity library (done in this change)

- `timewarp-identity.csproj` sets `EnableDomainModelGeneration`, adds `TimeWarp.Ramani.Classes`
  compile-only and private (`ExcludeAssets="runtime" PrivateAssets="all"`, as web-domain), and a
  `CompileDomainProfile` target writes the web profile to `obj/domain-profile/domain-profile-model.g.cs`
  with the namespace changed to `TimeWarp.Identity.DomainModel`.
- Why a build-time copy and not the same file: web-infrastructure and the test projects see the
  library's internals (`InternalsVisibleTo`) and compile the web profile too, so one full name in
  both would be CS0436, a warning that fails the build. Why not a shared package: the profile must
  stay internal (a public profile is CA1034 on every nested stereotype), and a generated app builds
  web-domain from template source while it takes the library as a package. The library is excluded
  from the template pack, so the path into the web app only builds in this repository. The target
  fails the build when the namespace line it replaces is missing, and the profile's Design region
  says so.
- The generators match the profile by UML name and stereotypes by simple name, so the namespace
  change does not matter to them.
- Probe (not committed): a scratch `probes-model.cs` in the library generated
  `TimeWarp.Identity.Probe.Domain.ProbeThing` (`Entity<PrincipalId>, IAggregateRoot`, private
  constructor, `NameMaxLength`) with 0 warnings. That probe also found gap G10 below: output goes
  to `<holder>.Domain`.
- Effect on package consumers of `TimeWarp.Identity`: no new package dependency (the nuspec gets no
  Ramani entry because of `PrivateAssets`), no public API change. The assembly gains one internal
  type, `TimeWarp.Identity.DomainModel.DomainProfile`, whose base type lives in
  `TimeWarp.Ramani.Classes.dll`, which consumers do not have at runtime. That only matters to code
  that enumerates every type in the assembly with `Assembly.GetTypes()`. Nothing in this repository
  does that to the identity assembly, and web-domain already ships the same shape. EF's
  `ApplyConfigurationsFromAssembly` tolerates unloadable types. `domain-model-runtime-assets-tests`
  (web-server graph has no Ramani package) passes with the library change.
- The library stays EF-free: `EnableEntityTypeConfigurationGeneration` stays off there, and the web
  app's hand-written configurations keep mapping Principal, Credential and SiteSettings.

### Requirement 2: generator gaps (filed)

Numbered after 636's G1–G6. Each child comes before the ports that need it.

| Gap | What | Needed by | Child |
|---|---|---|---|
| G7 | «Row» stereotype: no «Id», no `Entity<TId>`, no `Version`; key from `Column(Key: true)` (string, typed id, or composite); generated structure and EF configuration, both in the holder namespace (no `.Domain`/`.Infrastructure`); private constructor, callers use a `Create` factory on the partial | all nine rows | 638-001 |
| G8 | `byte[]` as `bytea`, and copy-on-get (private readonly field, copying getter, field-access mapping) | FeedbackAttachmentBytes, ProfileAvatar, Credential | 638-002 |
| G9 | «Row» one-to-one cascade foreign key (shared key), and a check constraint | ProfileAvatar, CreditBalance | 638-003 |
| G10 | Generated types in the holder namespace (library types stay `TimeWarp.Identity`), library goldens, library `Definition()` tests | Principal, Credential, SiteSettings | 638-004 |
| G12 | Store-owned `Version`: an opt-in generated constructor that takes `long version` and calls `base(id, version)` (the emitter calls `base(id)` today, which resets `Version` to 0, and the setter is private) | Principal, Credential, SiteSettings | 638-004 |
| G11 | Many-valued non-string attribute on an «Entity» (`IReadOnlyList<EntraAcceptedTenant>`); check a single-valued hand-written record attribute (`RegisteredWith`) | SiteSettings, Credential | 638-005 |

The store-owned `Version` is gap G12 (review round 1 M1 corrected the first pass, which called it
not a gap). Porting the three library types as non-root «Entity» classes, off `IAggregateRoot`,
keeps `AggregateDbContext` from bumping `Version` a second time, but the generated constructor
calls `base(id)` and would drop the version each store's `Snapshot(version)` passes. 638-004 adds the
switch; 638-011 to 638-013 set it and test a nonzero version round trip and a stale update.
Get-only members use `ReadOnly` (636-007); derived members and optional typed ids use 636-005.

Row namespaces and construction (review round 1 M2, M3): 638-001 generates a «Row» and its
configuration in the holder namespace, so every existing row namespace is kept, and makes the
constructor private. 638-007 moves the `PrincipalRoleAssignment` configuration into the row's
namespace (nothing names it elsewhere). 638-007, 638-009 and 638-010 add `Create` factories and
change their store call sites; 638-006 and 638-008 already have private constructors and factories.

### Requirement 3: plain row placement (decided)

From current ownership: each row has its own writer, its own key, and is not loaded with an
aggregate, so each becomes a modelled «Row» of its own. Putting one inside an aggregate would change
its write path or schema.

| Row | Placement | Why | Port |
|---|---|---|---|
| PrincipalRoleAssignment | «Row», composite key | host join; the packaged Principal cannot own a web role id; replace-set store; no FK | 638-007 |
| PrincipalAgentScopeGrant | «Row», composite key | same as above | 638-007 |
| ProfileAvatar | «Row», key ProfileId, cascade FK | upserted by its own store; bytes stay out of profile reads | 638-010 |
| FeedbackAttachmentBytes | «Row», key StorageKey | blob port writes it; no FK by design | 638-009 |
| CreditBalance | «Row» in the ledger model | direct SQL upsert; check constraint | 638-008 |
| CreditDebit | «Row» in the ledger model | direct SQL insert | 638-008 |
| CreditReceipt | «Row» in the ledger model | direct SQL insert | 638-008 |
| ConsumedPaymentReference | «Row» in the ledger model | insert-once reference store | 638-008 |
| ProtectedSecret | «Row», key Name | only the secret store writes it | 638-006 |

### Requirement 4: children (filed under `kanban/to-do/`)

| Id | Title | Depends on |
|---|---|---|
| 638-001 | Add a Row stereotype for modelled persistence rows | — |
| 638-002 | Emit binary and copy-on-get byte array attributes | — |
| 638-003 | Emit a row foreign key and a check constraint | 638-001 |
| 638-004 | Generate identity library models in the library namespace | — |
| 638-005 | Emit many-valued value-object attributes on an entity | — |
| 638-006 | Port ProtectedSecret to a Ramani row | 638-001 |
| 638-007 | Port the principal role and scope rows to Ramani rows | 638-001 |
| 638-008 | Port the credit and payment rows to Ramani rows | 638-001, 638-003 |
| 638-009 | Port FeedbackAttachmentBytes to a Ramani row | 638-001, 638-002 |
| 638-010 | Port ProfileAvatar to a Ramani row | 638-001, 638-002, 638-003 |
| 638-011 | Port Principal to a Ramani model | 638-004 |
| 638-012 | Port Credential to a Ramani model | 638-002, 638-004, 638-005 |
| 638-013 | Port SiteSettings to a Ramani model | 638-004, 638-005 |

Ids were reserved with `ganda kanban reserve --parent 638`. The kitchens land with this branch.

### Fold-in

- `skills/tw-aggregate-pattern` "Which types are modelled": the identity library can use the
  profile (and how), the three library types port as non-root «Entity», each plain row is a «Row» of
  its own, and why.
- Design regions: the profile (library copy), Principal, Credential, SiteSettings, and the nine row
  configurations name their placement and the child that ports them.

## Checklist additions

None.

## Refactor proposal

None.

## Spec corrections

None.

## Results

The TimeWarp.Identity library can now use the domain profile and the domain model generator.
It compiles a build-time copy of the web app's `DomainProfile` under `TimeWarp.Identity.DomainModel`,
which avoids CS0436 across `InternalsVisibleTo`. It references Ramani compile-only and private, so
package consumers take no new dependency, and it turns on `EnableDomainModelGeneration`. A throwaway
probe model in the library generated its aggregate. The rest of the task is decided and filed as
13 child tasks. Five generator children come first: a «Row» stereotype (holder namespace, private
constructor with `Create` factories), binary and copy-on-get `byte[]`, a row foreign key and check
constraint, library-namespace output with goldens and a constructor that keeps the store-owned
`Version`, and many-valued value-object attributes. Eight ports follow. All nine plain rows become modelled «Row»s of their own,
keeping their writers and schema. Principal, Credential and SiteSettings port as non-root «Entity»
classes, so the store keeps owning `Version`, through a generated constructor that passes it to
`base(id, version)`. `skills/tw-aggregate-pattern` and the affected Design
regions record the placements.

### How to validate

**Smoke**

```bash
./bin/dev build
./bin/dev template-smoke
./bin/dev test tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs tests/libraries/timewarp-identity-tests/principal-tests.cs tests/libraries/timewarp-identity-tests/credential-tests.cs tests/libraries/timewarp-identity-tests/in-memory-site-settings-store-tests.cs
grep -n "namespace" source/libraries/timewarp-identity/obj/Release/net11.0/domain-profile/domain-profile-model.g.cs
ls kanban/to-do | grep '^638-'
```

**Expect**

- Template smoke succeeds: the default generated app builds against the packed `TimeWarp.Identity`, which carries no Ramani dependency.
- Build passes with 0 warnings and 0 errors, and the library's `obj/.../domain-profile-model.g.cs` declares `namespace TimeWarp.Identity.DomainModel;`.
- The runtime-assets test still finds no Ramani package in the web server's graph.
- Thirteen `638-NNN` kitchens, each with `## Parent` 638 and the `## Depends on` in the table above.
- 638-001 places a «Row» and its configuration in the holder namespace with a private constructor; 638-004 includes the store-owned `Version` constructor; 638-007, 638-009 and 638-010 name their `Create` factories and call sites; 638-011 to 638-013 test a nonzero `Version` round trip and a stale update.

**Gates run on this tree**

- `./bin/dev build`: PASS, 0 errors, 0 warnings (108.5s).
- No test file was added or edited. Covering test files, in one `./bin/dev test` call: PASS, 12 passed, 0 failed.
  - `tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs`: passed (web-server graph and copy-local have no Ramani).
  - `tests/libraries/timewarp-identity-tests/principal-tests.cs`: passed.
  - `tests/libraries/timewarp-identity-tests/credential-tests.cs`: passed.
  - `tests/libraries/timewarp-identity-tests/in-memory-site-settings-store-tests.cs`: passed.
- `./bin/dev lint-skills`: PASS (the skill changed).
- `ganda repo audit --fix`: pass, 47 passed, 0 failed, 0 warnings; it changed nothing.

**Gates run on the fix-pass tree (review round 1)**

This pass changed kanban child specs, `work.md` and `skills/tw-aggregate-pattern`; no production
code and no test file, so no test file ran again (the covering tests above are unchanged).

- `./bin/dev build`: PASS, 0 errors, 0 warnings (174.6s).
- `./bin/dev template-smoke` (default variant; no `#if` flag or template symbol changed, so no `--matrix`): SUCCEEDED, the generated app built against the packed `TimeWarp.Identity` 2.0.0-smoke.
- `./bin/dev lint-skills`: PASS (the skill changed).
- `ganda repo audit --fix`: pass, 47 passed, 0 failed, 0 warnings; it changed nothing.

**Merge of origin/master (verify fix pass)**

origin/master `90f008f53` ("land kanban 638") published the board state of `b7c923ec7` and
conflicted with this branch's round-1 fixes in `work.md` and eight child `task.md` files
(638-001, 004, 007, 009, 010, 011, 012, 013). Each of master's copies is byte-identical to that
file at `b7c923ec7` (the children also at `c0bdd9062` and `fd321088c`), so the branch side
already contains master's change; the merge takes the branch side and leaves the tree equal to
`d0c845dc1` apart from this note. Only kanban markdown conflicted, so no test file covers it.

- `./bin/dev build`: PASS, 0 errors, 0 warnings (153.9s).
- Test files: none (no test file added or edited; only kanban markdown conflicted).
- `ganda repo audit --fix`: pass, 47 passed, 0 failed, 0 warnings; it changed nothing.

### Review round 1

General review at effort 3 of b7c923ec79f5269ee79cb932b17604603b9d8869 requires a fix pass.
Four bugs remain open (M1–M4), with zero suggestions, nits, fixed findings or exceptions.
Cover versioned snapshots, row construction, namespace placement and the missing template smoke
record. See [framework](review/review-framework.md) and [merged findings](review/round-1/merged.md).
Final disposition is pending re-review.

Fix pass (2026-12-19), all four addressed:

- M1: store-owned `Version` is now gap G12, in 638-004 (opt-in generated constructor calling
  `base(id, version)`); 638-011, 638-012 and 638-013 set it and test a nonzero version round trip
  and a stale update. The skill's "Before a port" list names it.
- M2: 638-001 keeps the generated constructor private and puts construction in a `Create` factory
  on the hand-written partial; 638-007, 638-009 and 638-010 name their factories, the store call
  sites they change, and the tests that cover the checks and the store paths.
- M3: 638-001 generates a «Row» and its configuration in the holder namespace with no suffix and
  tests the full names; 638-007 moves the `PrincipalRoleAssignment` configuration into the row's
  namespace.
- M4: `./bin/dev template-smoke` (default) ran and passed; recorded under Results and How to validate.

### Review round 2

Clean after two general reviews (effort 3, then 2). All four bugs M1–M4 are fixed.
There are no open findings, suggestions, nits, exceptions or escalations. The generator
children now cover versioned snapshots, private row construction and namespace placement
before the affected ports. The fix pass recorded a successful default template smoke run.
The original task and restatement agree on scope. The Session and Gate entries confirm
Steven completed the prerequisite review. No gates were rerun during review.

See the [framework](review/review-framework.md), [merged review](review/round-2/merged.md)
and [verdict](review/round-2/verdict.json).

## Session

- Review round 2 (2026-12-19), general, effort 2, Codex 01a28bf5-33ec-7552-9fac-06290d35f86b, uncapped. The record helper (gpt-6-luna) checked the task and validation record read-only.

- Review round 1 (2026-12-19), general, effort 3, Codex 01a28be0-3368-7002-99ae-fbfa8c268ca1, uncapped. Read-only exploration by inspect (gpt-6.2-sol, 019cc62c-afc5-7d93-8128-72e3b42ae9bd).

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 0817be6e-4972-4c14-886a-fefe0b68934b, max-turns 500, Blocked — 2026-12-19T00:56:18Z

- Earlier Blocked park (2026-12-19), recorded by the host under `## Blocked`: Steven's review of the 636 ports was not in `task.md`. Cleared when Steven recorded it in `task.md` `## Session`; this pass removed the stale section.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session da393c42-4e92-41ee-9ff0-3882ff1a156b, max-turns 500, Done — 2026-12-19T01:16:42Z
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 200), artifacts verdict.json — 2026-12-19T01:18:50Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 33ae5930-6f01-4131-babf-ef521c24151c, max-turns 500, Done — 2026-12-19T01:35:06Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 8ae69671-6f75-4db4-a633-6926552dcd26, max-turns 500, Done — 2026-12-19T01:39:12Z
- Conflict: verify found origin/master (90f008f53) conflicting in kanban/to-do/638-001-add-a-row-stereotype-for-modelled-persistence-rows/task.md, kanban/to-do/638-004-generate-identity-library-models-in-the-library-namespace/task.md, kanban/to-do/638-007-port-the-principal-role-and-scope-rows-to-ramani-rows/task.md, kanban/to-do/638-009-port-feedback-attachment-bytes-to-a-ramani-row/task.md, kanban/to-do/638-010-port-profile-avatar-to-a-ramani-row/task.md, kanban/to-do/638-011-port-principal-to-a-ramani-model/task.md, kanban/to-do/638-012-port-credential-to-a-ramani-model/task.md, kanban/to-do/638-013-port-site-settings-to-a-ramani-model/task.md; implement merges that commit and resolves (try 1 of 2) — 2026-12-19T01:35:09Z
