# Restore CodeAlta discovery of three architecture skills

## Description

Make `/tw-agent-context-regions`, `/tw-slice-isolation` and `/tw-web-api-contracts` available through CodeAlta’s skill menu across providers.

On TWE-002 on 2026-12-24, Ganda had installed all 44 managed skills in `~/.alta/skills`. CodeAlta 5.4.1 listed 40. For these three, the installed files matched the repository sources byte for byte, but `alta skill show <name>` returned `skill.notFound`. The fourth missing skill belongs to timewarp-flow task 275.

All three use `when-to-use` in their YAML headers. CodeAlta’s guide lists `when_to_use` and warns about unknown fields. Confirm the parser diagnostic before choosing a fix.

## Propagation

likely

## Checklist

- [ ] Reproduce the failure and record the reason shown under Settings → Skills → Needs attention, or isolate the failing metadata with a minimal test.
- [ ] Correct the source headers in `skills/tw-agent-context-regions/SKILL.md`, `skills/tw-slice-isolation/SKILL.md` and `skills/tw-web-api-contracts/SKILL.md`. Keep the existing names, activation cues and instructions usable across harnesses. Leave Ganda-managed copies untouched.
- [ ] Run `./bin/dev lint-skills`. Validate the candidate files in CodeAlta using a temporary skill folder or a synced target that contains the fix.
- [ ] After reload, confirm each name resolves with `alta skill show` and appears in the slash picker. Record the results and how to reproduce them in `work.md`.

## Session

- Created: 01a2a5f7-d393-7390-a60a-d7a7f8ba1916 (2026-12-24)

_This task was filed by [CodeAlta](https://codealta.io)._
