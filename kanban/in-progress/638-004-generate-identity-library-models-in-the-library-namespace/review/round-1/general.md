# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3c0939aa8bf66f6a75f0251be936aa9fec37e99a..20d364a2284c848182a0e1d01033ca5e09184d92
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: skills/tw-aggregate-pattern/SKILL.md:172

The skill that owns this rule (task.md names tw-aggregate-pattern) is now stale. Lines 172-175 still list as missing, 'Before a port': generated types in the library namespace, library goldens, and a constructor that forwards the stored Version, and they say the constructor 'calls base(id) today, which resets Version to 0'. This change delivers all three. The Stereotypes bullet (line 220) also lists only «AggregateRoot» (Table, Schema) and never mentions «Entity» or the new tags. The skill ships to generated apps, and the 638-011/012/013 port implementers will read it. Fix: rewrite the TimeWarp.Identity bullet so the only remaining gap before a port is the many-valued value-object attribute for SiteSettings. Name the switches there: Entity(UseHolderNamespace: true), which sets the namespace for the whole model, and Entity(StoreOwnedVersion: true), which gives a trailing long version and base(id, version). Add «Entity» (Table, Schema, UseHolderNamespace, StoreOwnedVersion) and AggregateRoot's UseHolderNamespace to the Stereotypes bullet, and add a why line.

### M2 — Severity: nit — Status: open

- Location: source/analyzers/timewarp-architecture-analyzers/generators/domain-model-reader.cs:20

The Design region still says 'the domain generator emits the enum into .Domain, imported by rows'. With UseHolderNamespace the enum goes into DomainNamespace, which can be the holder namespace itself. Fix: change the wording to 'into the model's domain namespace (DomainNamespace), imported by rows'.

## Reviewer notes

I reviewed the task diff 3c0939aa8..20d364a2: the generator reader, model, emitter and profile changes, the new analyzer tests, the identity-tests csproj, the runtime-assets test, and the dev-cli golden collection. I traced DomainNamespace and TypeNamespace through every emitter and through the EF configuration emitter. Entity and value-object types move together, and rows keep the holder namespace. BoolTag reads the inherited tags, and AggregateRoot cannot set StoreOwnedVersion, which matches the requirement that only an «Entity» can ask for it. The constructor emission keeps base(id) as the default, and the base(id, version) constructor exists on the identity types and in the test fixture. TryCollect skips the timewarp-identity emit directory when the library comes in as a package. The Purpose and Design regions in the new test file are present. Everything the task requires is implemented and tested. The open findings are documentation drift: M1, the owning skill still describes the gaps as missing and omits the new tags; M2, a stale '.Domain' comment in the reader's Design region.
