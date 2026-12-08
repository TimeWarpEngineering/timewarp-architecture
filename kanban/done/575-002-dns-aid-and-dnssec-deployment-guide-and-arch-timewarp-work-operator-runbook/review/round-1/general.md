# Round 1 — general
**Date:** 2026-12-09
**Scope reviewed:** branch `task/575-002-dns-aid-and-dnssec-deployment-guide-and-arch` vs merge-base `701f26839`. Files: `skills/tw-deploy/SKILL.md`, `skills/tw-deploy/references/dns-aid-and-dnssec.md`, `kanban/in-progress/575-002-dns-aid-and-dnssec-deployment-guide-and-arch-timewarp-work-operator-runbook/runbook-dns-aid.md`, and the task move. Compared with `## Goal (implementer restatement)`, the original requirements and notes, task 112's grey-cloud paragraph, and the recorded `## Results` / `### How to validate`.

## Summary

The change adds the reusable DNS-AID and DNSSEC guide, links it from `tw-deploy` operator steps, and adds a copy-paste runbook for `arch.timewarp.work`. The guide's ServiceMode `SVCB` values for `_index` and `_a2a` match the task, `_mcp` is omitted until a live endpoint ships, the optional ARD `TXT` is at `_catalog._agents`, DNSSEC includes the registrar `DS` and the grey-cloud note, and both files verify with Cloudflare DoH plus `POST https://isitagentready.com/api/scan`. The runbook pins an explicit grey-cloud `A` for `arch.timewarp.work` before the `_agents` names, which is the right guard when that name is only answered by `*.timewarp.work`. The restatement matches the original task. Recorded gates cover `./bin/dev lint-skills` and `./bin/dev build`; `ganda repo audit` is left to the host audit node, which owns it. No product code changed, and `SKILL.md` is 499 lines.

## Issues

None.
