# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: a0a95fe1456cf3597b42f9c9f3d7ae5147c2f83b..af5b0e2832bbe229bb17e7b1c4242651a8639abf
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/grpc/features/superhero/superhero/superhero-response-contracts.cs:18

Opportunity (deletion). The private wire List, the lazy getter that builds a new Collection wrapper on every read, and the copying init accessor are not needed, and the Design region's reason for them is false. It says protobuf-net leaves a missing repeated Collection null, so the wire member is 'the private List it already constructs'. protobuf-net leaves a missing List null too, which is why the getter needs `??= []`. Trigger (produced): any empty batch, which omits field 1. Targeted command: `dotnet run probe.cs`, a throwaway protobuf-net 3.2.52 runfile in /tmp, run to check that Design claim. Results: absent uninitialized List = null; absent uninitialized Collection = null; absent Collection initialized with `= []` = empty, count 0. The initialized Collection also wrote the same bytes as the List shape and cross-read both ways. Impact: this template demo contract ships to generated apps with a pattern justified by a wrong fact. Fix: replace the field and property with `[ProtoMember(1, Name = "Superheros")] public required System.Collections.ObjectModel.Collection<SuperheroDto> SuperheroCollection { get; init; } = [];`. Rewrite the Design region to say the initializer keeps an absent field empty, and correct the matching sentence in work.md Results. Recurrence: the existing superhero-response-serialization-tests.cs already covers equal bytes, cross-read and the empty case; rerun it after the change.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/grpc/features/superhero/superhero/superhero-response-contracts.cs:19

Opportunity (naming). The private field `superheroList` is camelCase. tw-csharp says class-scope members, fields included, are PascalCase, and the .editorconfig comment says type members are PascalCase. A search of source/ found no other camelCase private field. The build stays quiet because the .editorconfig naming rules cover only const and static fields, not private instance fields. Trigger (produced): the field as committed. Impact: the shipped template shows a style the repo does not use. Fix: the M1 fix deletes the field; if the field stays, rename it `SuperheroList`. Recurrence: a private instance field naming rule in .editorconfig would catch it; that is a separate change and is not required here.

## Reviewer summary

Round 1 review of task 652 at af5b0e283, scope a0a95fe14..HEAD. All nine released diagnostics are fixed at the source.

What holds up:
- The five CA1062 sites have ThrowIfNull guards, and the project-level CA1062 suppression is gone.
- The Aspire type is now ServiceDefaultsExtensions. I found no remaining reference to the old type or file name outside kanban.
- The weather Days value is formatted with the invariant culture and omitted when null.
- SuperheroResponse no longer exposes a List, and protobuf field 1 is unchanged.
- No inventory record still names 652. The records that remain point at open task 657.

Two findings are open, both in superhero-response-contracts.cs:
- M1 (suggestion): the private wire list and the wrapping property are unnecessary, and the Design region's reason for them is wrong. An initialized Collection property does the same job in one line.
- M2 (nit): the new private field is camelCase, but class-scope members are PascalCase here. Fixing M1 deletes the field.

I ran one targeted command, a throwaway protobuf-net 3.2.52 runfile in /tmp, to check the Design region's claim. An absent repeated List deserializes to null, just like an uninitialized Collection. An initialized Collection deserializes to empty, writes the same bytes as the List shape, and reads across both ways. The probe ran outside the repo, so the fix still needs the existing superhero wire test rerun.

I did not run the build, tests, template smoke or audit. The recorded Results cover them and report all passing. The implementer restatement matches the task, so there is no misread to record.

## Reviewer detail

fix pass needed for open findings M1, M2
