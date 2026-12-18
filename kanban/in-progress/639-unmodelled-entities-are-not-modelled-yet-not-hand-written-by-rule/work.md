## Session

- Implementation: Codex (2026-12-18), task 639.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-18T05:16:14Z

## Goal (implementer restatement)

- Every entity will be modelled with Ramani (task 638). Say what is not modelled yet and why.
- Docs and comments only. No behavior, model, or generator change.
- Change “Which types are modelled” and other fold-in wording in skills/tw-aggregate-pattern/SKILL.md for Principal, Credential, SiteSettings and the nine plain rows. Name each gap and point to task 638.
- Change the Design regions of principal.cs, credential.cs, site-settings.cs and every plain-row configuration annotated by 636.
- Keep domain behavior hand-written and refused shapes (TWE021) hand-written until supported.
- Search the repo for other hand-written entity rules, excluding RFC resolutions. Change them or record true rules.
- Run dev build (0/0), dev lint-skills and ganda repo audit --fix.

## Notes

The search of skills and Design regions also found the web DomainProfile and the store concurrency section. Remaining hand-written rules cover behavior, projections, and generator gaps such as Activity's value-object shape and AgentHumanLink mappings. RFC resolutions remain historical.

## Results

The aggregate skill and Design regions now explain why the three Identity entities and nine plain rows are not modelled yet. They point to task 638 for Ramani support and row placement. Domain behavior remains hand-written, and refused shapes await generator support. Only documentation and comments changed.

### How to validate

- Smoke — Read “Which types are modelled” and search the Identity and web Design regions for task 638.
- Expect — All twelve types have a current gap or placement decision. No entity has a permanent modelling exclusion.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev lint-skills` passed all 17 skills and both eval files.
- `git diff --check` passed. The source diff contains only comments, so no production behavior or test files require a targeted run.
- `ganda repo audit --fix` passed all 47 checks with 0 warnings.
