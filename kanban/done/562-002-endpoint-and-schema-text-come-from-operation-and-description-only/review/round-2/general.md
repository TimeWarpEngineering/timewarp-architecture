# Round 2 — general
**Date:** 2026-12-04
**Scope reviewed:** branch `task/562-002-endpoint-and-schema-text-come-from-operation-and` vs `master`. Round 1 covered the product change through `bf57cbf0f`. This round re-reads that change against the task and the implementer restatement, and reviews the later product delta: `contracts-generator-test-fixture.cs` in `a3fe36cb8`.

## Summary

OpenAPI text still has one source per piece. The FastEndpoint generator emits `s.Summary` from `[Operation].Description` and `s.Description` from `[Operation].Details`, and the generated class has no `///`. Schema and parameter text comes from `[Description]` through `OpenApiMemberDescription`, including the same interface walk the deleted XML reader used. FastEndpoints.OpenApi still has no switch to stop reading `<assembly>.xml`; `Directory.Build.props` and `Directory.Build.targets` keep that file off host and test bins, and `open-api-description.cs` says so in Design. The implementer restatement matches the task: `Details` is the long-description property on TimeWarp.Contracts 2.0.0-beta.36, and TWA0035's gate is a routed contract (hosted or hand-served, not client-only). No misread.

The only product edit after round 1 adds `System.Runtime` and the `DescriptionAttribute` assembly to the ContractsGenerator test compilation. Generated route members use `global::System.ComponentModel.Description`, which a net11.0 SDK compilation already references and this bare compilation did not. The summary tests still attach contract XML and pass it as an AdditionalFile, then assert that text is absent from the endpoint. Recorded `## Results` cover the original gates, and the CI note records the sourcegenerator suite at 178/178 after the fixture fix. No new defect.

## Issues

<!-- None. -->
