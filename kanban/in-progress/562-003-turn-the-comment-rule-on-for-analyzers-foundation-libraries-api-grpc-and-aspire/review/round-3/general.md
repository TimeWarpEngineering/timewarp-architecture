# Round 3 — general
**Date:** 2026-12-03
**Scope reviewed:** fix commit `8141cb5c9` (implement-fix-3) against `8ec4dcae2`: nine `.cs`
files (Design text only) plus the kitchen. Re-verified round-2 open M1, M5, M7.

## Summary

The fix pass changes Design comment text only. Every round-2 M1 site now names its subject, and
the parentheses balance. In `web-server-resource.cs` the null case reads "AddRunModeTooling returns
null in publish mode", and the inspector sentence no longer has a dangling `(`. In
`publish-target.cs`, "WithDashboard stays off" replaces the fused `( No dashboard` fragment. In
`ingress-resource.cs`, the CORS-origin fragment is labelled `AddRunModeProject:`, and the
CORS code sits in that method at line 249. The HTTP-hop paragraph is labelled `ConfigureRoutes:`,
and "ForwardPublicHost sends the destination host" now has its subject. The `/api` prefix sentence
is closed and split ("WebServerApiRoutePrefixes.All is generated from …"). In
`agent-public-key.cs` the stray `)` is gone. I checked each new label against the code:
`AddRunModeProject` (line 209), `ConfigureRoutes` (line 324), `ForwardPublicHost` (line 332),
`AddRunModeTooling` (`web-server-resource.cs` line 86), and `WithDashboard(enable/enabled: false)`
(`publish-target.cs` lines 214-234) all exist. In `cose-key.cs` the review label is gone and the
weak-RSA import fact stays (M5). The two "hand-written alias" parentheticals and the two blank
lines inside Design regions are gone (M7). No constraint text was lost.

The recorded gates for implement-fix-3 cover a comment-only delta: `dev build`, per-file tests
for every touched area, and `ganda repo audit`. Template-smoke was rightly skipped because no `#if`
neighbour changed. The `contract-agreement-analyzer-tests.cs` run was refused because of a
substring filter collision. The only change in `contract-agreement-types.cs` is one blank line
removed inside a `#region`, so that gap carries no risk, and CI runs the project.

Command run this round: one read-only `rg` over the comment lines in the six areas, for
`round-N`, a dangling `(`, and "security review". It found no hits. I ran no build, test, or
audit.

Cosmetic, not raised: at `ingress-resource.cs:137` (121 chars) and `page-source-generator.cs:65`
the comment reflow is ragged. No line-length rule applies, and both files already have many
lines longer than 100 characters.

## Issues

None.
