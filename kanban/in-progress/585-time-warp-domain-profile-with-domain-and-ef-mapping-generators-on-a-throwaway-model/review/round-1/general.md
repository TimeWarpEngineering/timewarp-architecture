# Round 1 — general
**Date:** 2026-12-10
**Scope reviewed:** branch `task/585-time-warp-domain-profile-with-domain-and-ef` vs `master`, checked against the task card, `## Goal (implementer restatement)`, task 580 fold-in item 5, and the Role generated-output sketch.

## Summary

The change adds `DomainProfile` («AggregateRoot», «Entity», «ValueObject», «Id», «Column», «Owned»), `DomainModelSourceGenerator`, and `EntityTypeConfigurationSourceGenerator`, proved on the Widgets and Gadgets throwaway models. The goldens match the Role mapping shape (table, schema, typed-id converter, `OwnsMany`, field access, Version pin). Operations are not emitted, which matches Q2 (a). The restatement matches the card; there is no misread. The profile's home and the Builder copy-local note are recorded deviations, and both hold up against the tree and the restored assets.

## Issues

<!-- None. -->
