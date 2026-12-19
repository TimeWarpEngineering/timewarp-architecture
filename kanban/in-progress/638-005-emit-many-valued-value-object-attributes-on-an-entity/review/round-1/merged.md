# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 6a20b1e540f2c3bc216de6030168d8691fcc8b7f..d2bfd65efc6e76a0f6121a41b06e3047be43a373
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

No findings.

## Reviewer summary

I reviewed task 638-005 in round 1 (effort 1, axis general) at commit d2bfd65e. The product change is in d9875fdf3. I found nothing, so no findings are open.

What changed: on a non-root «Entity», `MapAttribute` now accepts a many-valued attribute whose element is a hand-written record (Roslyn `IsRecord`) or a model «ValueObject» (collected by name in `DomainModelReader`). It emits `global::System.Collections.Generic.IReadOnlyList<T>`. The property gets the usual setter (`private set`, or get-only with «ReadOnly»). Because the list is marked as a reference type, the constructor also gets a `ThrowIfNull` guard. «AggregateRoot», «Row» and «ValueObject» still raise TWE021, and so does a «JsonbStringList» attribute, which keeps its own path. The TWE021 message now names the new case, and no test or doc depended on the old wording.

Single-valued records such as `RegisteredWith` already bound through Roslyn. `Results` records this, and a test asserts the generated property. The new entity test checks the record list, the value-object list and the single record, and it compiles the output with zero errors. Two refusal tests cover a value-object list on a root and a record list on a row. In the skill, "Refused vs. not expressible" now has the two accepted list cases and says the host maps the list. The Design region in `domain-model-reader.cs` is updated too.

The implementer's restatement copies the task's requirements and checklist, so there is no misread.

Gates: I ran no build, test or audit. The implementer recorded passing runs of `dev build` (0 warnings), the three targeted test files, `dev lint-skills`, `dev regenerate-generated` (no golden changes) and `ganda repo audit --fix`.

One limit, not a finding: `IsRecord` is false for a record struct loaded from a referenced assembly. A list of such a type would still be refused. None of our own models need that today.

Kitchen: I added a review disposition to `work.md` `## Results` and a reviewer line to `## Session`. I left both unstaged for the host. The branch is 17 commits behind master; the host's merge handles that.
