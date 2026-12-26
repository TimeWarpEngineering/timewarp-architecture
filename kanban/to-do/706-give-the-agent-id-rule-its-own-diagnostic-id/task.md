# Give the agent id rule its own diagnostic id

## Description

Two unrelated rules are both called TWA0055: one in this repository and one in TimeWarp.SourceGenerators. A setting for one also changes the other. Renumber the rule in this repository to TWA0058, or the next free id. This card is also recommendation T29 of the repository review in task 663. Do not file it twice.

## Checklist

- [ ] **RR-basecall-01:** `TWA0055` names two unrelated rules in one compilation.

## Notes from the review

- Keep TWA0055 for the rule in TimeWarp.SourceGenerators, `override-calls-base-analyzer.cs`. Renumbering that one would break the `exempt_methods` settings that architecture, ganda and state already have.
- Change the id in `source/analyzers/timewarp-architecture-convention-analyzers/agent-id-reference-analyzer.cs`, the release notes and the shipped skills.
- List TWA0055 in this repository's id ledger as owned by TimeWarp.SourceGenerators.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 55e110f47.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven approved filing this on 2026-12-26. It is recommendation T4 of the repository review in TimeWarpEngineering/timewarp-source-generators#062. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
