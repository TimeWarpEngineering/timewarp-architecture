# Round 1 — general
**Date:** 2026-12-04
**Scope reviewed:** branch `task/562-002-endpoint-and-schema-text-come-from-operation-and` vs `master` (the OpenAPI text change, the contract moves, TWA0035, the skill, and the recorded gates)

## Summary

OpenAPI text now has one source per piece. The FastEndpoint generator emits `s.Summary` from `[Operation].Description` and `s.Description` from `[Operation].Details`, with no `///` on the generated class. Schema and parameter text comes from `[Description]` through `OpenApiMemberDescription`, including the same-named interface property, and the one `<example>` is `[Example]` written by `OpenApiExample`. The implementer restatement matches the task: `Details` is the long-description property from TimeWarp.Contracts 2.0.0-beta.36, routed contracts (including hand-written endpoints) are the TWA0035 gate, and FastEndpoints' XML lookup is starved by keeping `.xml` off host and test bins rather than by a switch the library does not have. Recorded `## Results` and `### How to validate` name the build, the generator and analyzer tests, the OpenAPI tests, `lint-skills`, `check-version`, `template-smoke` (including the NU5026 fix), and `ganda repo audit`. No product defect turned up in the diff.

## Issues

<!-- None. -->
