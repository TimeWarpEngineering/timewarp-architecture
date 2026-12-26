# Drop two workarounds after the next Ramani release

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- TimeWarpEngineering/timewarp-ramani#070
- TimeWarpEngineering/timewarp-ramani#077

This waits for the next release of `TimeWarp.Ramani` with the tasks above in it. Steven decides about releases.

## Checklist

- [ ] **RR-class-generator-03:** The only consumer of the Sources package has to rewrite the files before it can compile them.
- [ ] **RR-uml-dsls-12:** The one real package model has to work around the DSL.

## What to do

- **Change:** delete the build target that rewrites the Sources files, and use `because:` instead of the model's own reasons. Its refusal table and its loop stay.

## Findings

### RR-class-generator-03

- **Where:** `S/timewarp-ramani-classes-generators-sources.csproj:27-30`; the workaround is in `ARCH/source/analyzers/timewarp-architecture-analyzers/timewarp-architecture-analyzers.csproj:17-20` and `:36-62`.
- **Fix:** add the two header lines when the package is packed, and ship the files as `.g.cs`. Do not put the header in the source files, because it would turn off this repository's own analyzers for them. The consumer can then delete its target.

### RR-uml-dsls-12

- **Where:** `P/package-model-builder.cs:54-60`; `P/package-conformance.cs:285-304`; the model is `ARCH/tests/architecture/architecture-conformance-tests/architecture-package-model.cs`.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T28 of the repository review in TimeWarpEngineering/timewarp-ramani#057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
