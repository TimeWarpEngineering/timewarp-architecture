## Session

- Implementation: Codex (2026-12-18), task 639.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-18T05:16:14Z
- Review oracle round 1: Claude Code (claude-opus-5-5), effort 1, roster general, turn cap 80 (2026-12-18).
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 397886d9-e741-4dde-8b24-2eb62f9b6aa7, max-turns 80, artifacts general.md, merged.md — 2026-12-18T05:18:23Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-18T05:27:04Z
- Review oracle round 2: Claude Code (claude-opus-5-5), effort 1, roster general, turn cap 80 (2026-12-18). Artifacts round-2/general.md, round-2/merged.md, disposition.md.

## Goal (implementer restatement)

- Every entity will be modelled with Ramani (task 638). Say what is not modelled yet and why.
- Docs and comments only. No behavior, model, or generator change.
- Change “Which types are modelled” and other fold-in wording in skills/tw-aggregate-pattern/SKILL.md for Principal, Credential, SiteSettings and the nine plain rows. Name each gap and point to task 638.
- Change the Design regions of principal.cs, credential.cs, site-settings.cs and every plain-row configuration annotated by 636.
- Keep domain behavior hand-written and refused shapes (TWE021) hand-written until supported.
- Search the repo for other hand-written entity rules, excluding RFC resolutions. Change them or record true rules.
- Run dev build (0/0), dev lint-skills and ganda repo audit --fix.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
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

### Review

- Round 1 (effort 1, general): 0 bug, 0 suggestion, 2 nit open (M1, M2). Disposition pending
  the fix pass. M1: two other 636 Design regions (`feedback-item-domain.cs`,
  `agent-human-link-domain.cs`) still say "stays hand-written" for a generator gap without
  "until supported". M2: reflow ragged comment wraps.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.
- The implementer restatement matches the task, so no misread was recorded.

### Fix pass 2

- M1 addressed. Activity and the AgentHumanLink mappings remain hand-written until the generators support their missing facets. The behavior rule is unchanged.
- M2 addressed. Reflowed the two payload comments, the non-root entity comment and the aggregate skill paragraph without changing their wording.
- Repeated the validation above on the fixed tree. The build, skill lint and audit passed with the same counts. Both findings concern prose only and neither names a test file.

### Review disposition

- Rounds: 2. Effort 1, roster general.
- Final counts: 0 bug, 0 suggestion, 2 nit (M1, M2) fixed, 0 wontfix, 0 open.
- Disposition: **clean**. Round 2 re-verified M1 and M2 on fix commit `18fca3992` and found no
  new issues in the fix delta. The goal restatement still matches the task, so no misread was recorded.
- Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`,
  `review/disposition.md`.
