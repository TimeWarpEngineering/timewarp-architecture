# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3c0939aa8bf66f6a75f0251be936aa9fec37e99a..20d364a2284c848182a0e1d01033ca5e09184d92
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-5)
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
- Location: skills/tw-aggregate-pattern/SKILL.md:172

The skill that owns this rule (task.md names tw-aggregate-pattern) is now stale. Lines 172-175 still list as missing, 'Before a port': generated types in the library namespace, library goldens, and a constructor that forwards the stored Version, and they say the constructor 'calls base(id) today, which resets Version to 0'. This change delivers all three. The Stereotypes bullet (line 220) also lists only «AggregateRoot» (Table, Schema) and never mentions «Entity» or the new tags. The skill ships to generated apps, and the 638-011/012/013 port implementers will read it. Fix: rewrite the TimeWarp.Identity bullet so the only remaining gap before a port is the many-valued value-object attribute for SiteSettings. Name the switches there: Entity(UseHolderNamespace: true), which sets the namespace for the whole model, and Entity(StoreOwnedVersion: true), which gives a trailing long version and base(id, version). Add «Entity» (Table, Schema, UseHolderNamespace, StoreOwnedVersion) and AggregateRoot's UseHolderNamespace to the Stereotypes bullet, and add a why line.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/domain-model-reader.cs:20

The Design region still says 'the domain generator emits the enum into .Domain, imported by rows'. With UseHolderNamespace the enum goes into DomainNamespace, which can be the holder namespace itself. Fix: change the wording to 'into the model's domain namespace (DomainNamespace), imported by rows'.

## Reviewer summary

Round 1 review of task 638-004 at 20d364a2, covering the task's own commits 3c0939aa8..HEAD (171 lines). I checked the code against the task.md requirements and the implementer's `## Goal` restatement. The restatement copies the task faithfully, so there is no misread and nothing went into Learnings.

The code meets every requirement:
- **Holder namespace:** `Entity`/`AggregateRoot` now take `UseHolderNamespace`. `DomainModel.DomainNamespace` drops the `.Domain` suffix for the whole model (entities, value objects, enums) when any class sets it, and rows keep the holder namespace. The profile's Design region names the switch.
- **Store-owned version:** `Entity` takes `StoreOwnedVersion`. The emitter then adds a trailing `long version` parameter and calls `base(id, version)`. Without it the constructor still calls `base(id)`, so existing goldens do not change.
- **Library goldens:** `EmitProjectNames` now includes `timewarp-identity`. `TryCollect` skips a missing emit directory, so builds that use the identity package still work.
- **Library tests:** `timewarp-identity-tests` gains a normal `TimeWarp.Ramani.Classes` reference, and `InternalsVisibleTo` already lets it see the library's internal models. A new runtime-assets test pins the Ramani and Builder DLLs. The existing test still shows no Ramani package in the web server's graph.
- **Tests:** the new analyzer tests cover the default, `UseHolderNamespace` (value object included) and `StoreOwnedVersion`, which together assert both namespaces and both constructor shapes.

The implementer's recorded `## Results` / `### How to validate` covers what this change needs: the build, the targeted test files, regenerate-generated with no diff, check-version, template-smoke and the audit. I ran no gates and no targeted command.

Two findings are open, both documentation drift:
- **M1 (suggestion):** tw-aggregate-pattern still lists these features as missing ("it calls base(id) today"), and its Stereotypes bullet omits «Entity» and the new tags. That skill ships to generated apps, and the implementers of 638-011, 638-012 and 638-013 will read it.
- **M2 (nit):** a Design comment in domain-model-reader still says enums are emitted into `.Domain`.

Both need a fix pass on this task id.

## Reviewer detail

fix pass needed for open findings M1 M2
