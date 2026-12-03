# Review framework

## Budget (by-diff)

- Lines changed: 1192
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Scope — task 565-003

**Date:** 2026-12-03
**Host task:** kanban/in-progress/565-003-web-spa-is-ca1515-clean/
**Diff scope:** branch `task/565-003-web-spa-is-ca1515-clean` against `4758a6f0c` (the merge of PR #748, task 565-002, which is the branch's base on master). The local `origin/master` ref is stale and still predates #748, so a plain `origin/master...HEAD` diff also picks up 565-002's web-server changes. Those changes are not in scope. In scope: 112 files, +801 / -212, excluding `kanban/`.
**Plan / brief:** task.md `## Description` and `## Goal (implementer restatement)`. Make web-spa CA1515-clean, sort the 503 non-component reports, make the "neither" types internal, and drop the project `NoWarn`.
**Effort:** 3 (by-diff budget), roster axis general
**Reviewer roster:** general (orchestrator, single pass)
**Session IDs:** review oracle, Claude Opus 5.5 (headless `ganda task work` review node)

## Ground rules

- Reviewers do not edit product code. They write only under `review/round-N/`.
- Severity is bug, suggestion, or nit. Every finding starts as open.
- Zero findings is a valid result. Do not invent issues.
- Check what the diff and the call sites around it actually do. Re-check any claim that can be proven false against the diff and the kitchen `## Results` and `### How to validate` record.
- Do not re-run a full build, a full test run, an audit, or the hooks.
- One targeted command may check one suspected bug. A missing or thin record is a finding.
- Earlier rounds are frozen. New work goes in `round-(N+1)/`.
