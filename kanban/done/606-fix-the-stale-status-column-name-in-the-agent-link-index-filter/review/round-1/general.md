# Round 1 — general
**Date:** 2026-12-12
**Scope reviewed:** branch `task/606-fix-the-stale-status-column-name-in-the-agent-link` against its merge-base with `master`, product commit `adc422487`.

## Summary

The open-link unique index filter is now built from `nameof(AgentHumanLink.AgentHumanLinkStatus)` and the Pending and Approved enum values, and the snapshot plus migration `20261212120000_FixAgentHumanLinkOpenIndexFilter` record that same predicate. Risk is low: the Designer model body matches the snapshot, and it differs from `20261211160000_AddAgentHumanLinkRevokedAt` only by the migration id and the filter text. The new test checks the mapped column name with no connection, then on EnsureCreated and on Migrate checks the unique index, a second Pending row, and a new row after Deny.

The goal restatement matches the original description, requirements, and acceptance criteria. It adds the Migrate path and the Denied-then-new-link case; the diff does both. That is a stricter reading, not a dropped requirement, so there is no misread under `## Learnings`.

Recorded gates cover the change and were not re-run: `./bin/dev build` 0 warnings, the new test class (Model 1/1, Live 2/2), and `ef-pending-migrations-probe-tests.cs`. File comparison of the Designer to the snapshot and to the previous Designer was inspection of the hand-authored migration, not a gate. No `"Status"` literal remains under `source/container-apps/web/features/agent-links/`. Down repeats Up on purpose: `20261204125937_RenameTypeStemColumns` renames the column, so Postgres already stores the predicate on `AgentHumanLinkStatus`, and a Down back to `"Status"` would fail while that column name is gone.

## Issues

<!-- None. -->
