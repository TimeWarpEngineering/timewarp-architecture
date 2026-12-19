# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 837ba004af7b6660f07c0a3016fc06621e09dbb2..255180ad63f23135e76c5cdff9b086eac3bc85e8
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Done

## Findings

No findings on this axis.

## Reviewer notes

I reviewed the Principal port: `principals-model.cs`, the reduced `principal.cs` partial, the generated golden, the new model definition tests and the `tw-aggregate-pattern` skill edit.

- **Structure:** the generated structure keeps every member the host's EF configuration and callers bind to: the private 8-parameter constructor with the same names, the getter and setter accessibility, and `base(id, version)` through `StoreOwnedVersion`. Principal stays a non-root «Entity», so `AggregateDbContext` does not bump `Version` a second time.
- **Derived members:** they are declared as partial properties, with bodies on the hand-written partial.
- **Goldens:** library goldens are collected because `timewarp-identity` is in `EmitProjectNames`.
- **Design region and skill:** both are reconciled, with no stale "not modelled yet" text left for Principal.
- **Implementer's record:** it covers each proof item in the spec: public API compared with apicompat and ILSpy, no pending model changes, the named store contract tests for the nonzero `Version` round-trip and the stale-update refusal, and the model `Definition()` test.

Conclusion: no findings.
