# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: a0a95fe1456cf3597b42f9c9f3d7ae5147c2f83b..af5b0e2832bbe229bb17e7b1c4242651a8639abf
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/container-apps/grpc/features/superhero/superhero/superhero-response-contracts.cs:18

Opportunity (deletion). The private wire List, the lazy getter that builds a new Collection wrapper on every read, and the copying init accessor are not needed, and the Design region's reason for them is false. It says protobuf-net leaves a missing repeated Collection null, so the wire member is 'the private List it already constructs'. protobuf-net leaves a missing List null too, which is why the getter needs `??= []`. Trigger (produced): any empty batch, which omits field 1. Targeted command: `dotnet run probe.cs`, a throwaway protobuf-net 3.2.52 runfile in /tmp, run to check that Design claim. Results: absent uninitialized List = null; absent uninitialized Collection = null; absent Collection initialized with `= []` = empty, count 0. The initialized Collection also wrote the same bytes as the List shape and cross-read both ways. Impact: this template demo contract ships to generated apps with a pattern justified by a wrong fact. Fix: replace the field and property with `[ProtoMember(1, Name = "Superheros")] public required System.Collections.ObjectModel.Collection<SuperheroDto> SuperheroCollection { get; init; } = [];`. Rewrite the Design region to say the initializer keeps an absent field empty, and correct the matching sentence in work.md Results. Recurrence: the existing superhero-response-serialization-tests.cs already covers equal bytes, cross-read and the empty case; rerun it after the change.

### M2 — Severity: nit — Status: open

- Location: source/container-apps/grpc/features/superhero/superhero/superhero-response-contracts.cs:19

Opportunity (naming). The private field `superheroList` is camelCase. tw-csharp says class-scope members, fields included, are PascalCase, and the .editorconfig comment says type members are PascalCase. A search of source/ found no other camelCase private field. The build stays quiet because the .editorconfig naming rules cover only const and static fields, not private instance fields. Trigger (produced): the field as committed. Impact: the shipped template shows a style the repo does not use. Fix: the M1 fix deletes the field; if the field stays, rename it `SuperheroList`. Recurrence: a private instance field naming rule in .editorconfig would catch it; that is a separate change and is not required here.

## Reviewer notes

Reviewed the product diff a0a95fe14..af5b0e283, its call sites, the template excludes, the suppression inventory, and the recorded Results against the task and the restatement.

Aspire: all five public extension methods guard their receiver, the CA1062 project suppression and its baseline entry are removed, and the rename to ServiceDefaultsExtensions leaves no stale reference outside kanban.

Weather: Days uses the invariant culture and an explicit NameValueCollection. A null value now gives the bare route instead of a trailing question mark, and the Design region records that. The new runfile covers null, positive and negative values under ar-EG and de-DE, and the api-jaribu-tests glob picks it up.

Superhero: field number 1 and the proto name are kept, both callers are updated, and the new test checks equal bytes, cross-reads and the empty case. The test folder is already excluded when grpc is off, and the new package reference sits inside a grpc region. The contract is more complex than it needs to be and its stated reason is wrong (M1), and its field breaks the casing convention (M2).

Suppressions: CA1724, CA1002, CA1305 and the runfile IDE0008 record stay with narrower reasons and now point at open task 657, which covers the remaining broad exceptions.

Recorded gates cover the build, the targeted tests, template smoke and the audit. The restatement matches the task.
