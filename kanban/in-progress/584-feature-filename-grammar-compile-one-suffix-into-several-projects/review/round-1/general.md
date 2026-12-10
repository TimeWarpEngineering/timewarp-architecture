# Round 1 — general
**Date:** 2026-12-10
**Scope reviewed:** branch `task/584-feature-filename-grammar-compile-one-suffix-into` vs `master`. Grammar JSON, generator, generated `.g.cs` and three `.g.props`, analyzer and generator tests, `skills/tw-feature-placement/SKILL.md`. Checked against the original task and `## Goal (implementer restatement)`.

## Summary

The grammar JSON gains `"sharedLayers": { "model": [ "domain", "infrastructure" ] }`. The generator validates that form and emits `-model.cs` compile globs inside each target layer's ItemGroup for web, api, and grpc, adds `model` to the membership regex and the analyzer `Layers` set, and does not emit a `{family}-model` project condition. A temp MSBuild fixture (not Role) is the proof that those globs put the file in domain and infrastructure only. The implementer restatement matches the task: the include list is family-agnostic layer names, which is what lets one JSON entry cover the web example and the api and grpc props. InternalsVisibleTo and the compile-only Ramani reference stay on later fold-in entries (585, 586), which this task's requirements do not include. Recorded results cover `dev build`, the generator and analyzer test files, `lint-skills`, and `template-smoke --matrix`. No issues.

## Issues

None.
