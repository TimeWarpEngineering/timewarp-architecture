# Update the well-known timewarp-identity agent skill for the 591 client and CLI

## Description

Task 591 (PR #789) shipped the agent identity .NET client (`AgentKeyPair`, `AgentIdentityClient`
in TimeWarp.Identity `clients/agent-key/`) and rebuilt `tools/agent-identity-cli` on it with new
agent-facing options. It documented them in `auth.md` only. It left the agent-facing skill
unchanged because `index.json` pins its digest. Agents that fetch the skill from
`/.well-known/agent-skills/timewarp-identity/SKILL.md` therefore see the old CLI and no client.

Update that skill so an agent can finish the ceremony from the skill alone, and update its
digest in the same commit.

Files:

- `source/container-apps/web/projects/web-spa/wwwroot/.well-known/agent-skills/timewarp-identity/SKILL.md`
- `source/container-apps/web/projects/web-spa/wwwroot/.well-known/agent-skills/index.json`:
  the `timewarp-identity` `digest` (`sha256:` + lowercase hex SHA-256 of the served bytes).
  `tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs` recomputes it
  and fails on a mismatch.

## Goal (implementer restatement)

An agent that reads only `/.well-known/agent-skills/timewarp-identity/SKILL.md` must be able to
enroll a key and get a bearer token with the tools task 591 shipped. Today the skill names the old
CLI commands (no `key-id`, no `--json` / `--raw` / `--key-file -` / `--no-store`) and does not
mention the .NET client.

Done when:

- The skill lists the CLI commands `keygen`, `key-id`, `register`, `token`, `whoami`, `demo` with
  the flags their `--help` prints, including `--json`, `--raw`, `--key-file -`, and `--no-store`.
- The skill has a non-.NET path (openssl P-256 key, `key-id` or the openssl SPKI one-liner,
  `register --json`, `token --raw`) and a .NET path (`AgentKeyPair` + `AgentIdentityClient` over a
  caller-owned `HttpClient`, register then token) that matches the client's real signatures.
- The register body field is `nickname`, never `label`.
- The skill and `auth.md` do not carry two copies of the same tooling text: one holds it, the
  other links. `llms.txt` (which also lists CLI commands) agrees.
- `index.json` carries the SHA-256 of the new skill bytes; the description changes only if the
  front matter does, and the two stay identical.
- `./bin/dev build` is clean and `agent-readiness-tests.cs` passes.

## Checklist

- [x] "Preferred tooling" lists the current CLI commands (`keygen`, `key-id`, `register`, `token`,
      `whoami`, `demo` as they exist in `tools/agent-identity-cli`) and the agent options:
      `--json` / `--raw` single-line output, `--key-file -` (key on stdin), `--no-store`.
      Take the flags from the CLI's `--help`, not from memory.
- [x] A short non-.NET path: generate a P-256 key with openssl and get the key id with
      `key-id` (or the openssl SPKI SHA-256 one-liner from 591's Results), then `register --json`
      and `token --raw`.
- [x] A short .NET path: `AgentKeyPair` + `AgentIdentityClient` over a caller-owned `HttpClient`
      (register, then token), matching the snippet in `auth.md`.
- [x] Register body field is `nickname` (591 fixed `label` → `nickname` in `auth.md`); check
      the skill does not say `label`.
- [x] Wording agrees with `auth.md`; when two say the same thing, keep one and link the other.
- [x] `index.json` digest updated for the new bytes. Update the `description` only if the
      skill's front-matter description changes, and keep the two identical.
- [x] `./bin/dev build` clean; `./bin/dev test tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs` passes.

## Review

- Round 1: Done
- Round 2: Blocked — open M1
## Notes

- If another file serves or quotes this skill's text (`llms.txt`, `host-discovery/SKILL.md`,
  the AI catalog), check it still agrees.
- The digest is hand-maintained; the test is the guard. A generator is out of scope.

## Resume note (2026-12-10): template-smoke red on PR #790 (redirected)

The first walk parked at merge: `template-smoke` failed (run 48513944515, deterministic). The
rebrand smoke for Contoso.Shop flagged `timewarp` in the skill's default key path
`~/.config/timewarp/agent-identity/default.pem` (SKILL.md line 83 at 6f64c743e).

An earlier version of this note said to reword that sentence. Steven 2026-12-10 overruled it:
keep the path. It is true in every generated app (`tools/agent-identity-cli/services/path-defaults.cs`
hard-codes it, and rebrand does not change it). It names TimeWarp tooling, not the app's brand,
like the `TimeWarp.<Library>` and `timewarp-identity` names the smoke already allows. Instances
sync with the template through a ledger, so text that is identical in every instance is wanted;
rebrand-sensitive wording would be drift.

Commits 522627fec and 56b773c75 reworded the path away. Undo that:

- [x] Restore the SKILL.md sentence that names `~/.config/timewarp/agent-identity/default.pem` as
      the default key file (the 6f64c743e text, line 83), keeping any other correct edits from
      those two commits.
- [x] In `tools/dev-cli/services/template-smoke/template-smoke-brand-surfaces.cs`, add a narrow
      pattern for that path (for example `\.config/timewarp/`) to `AllowedDependencyNames()`,
      and extend the Design comment above it to say why (the identity CLI's own config folder).
      Do not allow bare `timewarp` and do not exempt the whole file.
- [x] A brand-surface test: text with `~/.config/timewarp/agent-identity/default.pem` passes;
      a bare `timewarp` in the same file still fails.
- [x] Recompute the `timewarp-identity` digest in `index.json` for the final bytes.
- [x] `./bin/dev build` and `./bin/dev template-smoke` (default variant) pass; record both in Results.

## Results

The well-known `timewarp-identity` agent skill now covers the task 591 tools, so an agent can
enroll a key and get a bearer from the skill alone. It lists every CLI command (`keygen`,
`key-id`, `register`, `token`, `whoami`, `demo`) with the options their `--help` prints
(`--json`, `--raw`, `--key-file -`, `--no-store`, `--nickname`, `--scopes`, `--force`), gives a
non-.NET path (openssl P-256 key, `key-id` or the openssl SPKI SHA-256 one-liner,
`register --json`, `token --raw`, the stdin form), and gives the .NET path (`AgentKeyPair` +
`AgentIdentityClient` over a caller-owned `HttpClient`, register then token). The ceremony table
now names the request bodies, with `nickname` (no `label`). The CLI and .NET detail that 591 put in
`auth.md` now lives only in the skill; `auth.md` keeps the two-client summary and links to the
skill. `llms.txt` lists `key-id` and links to the skill instead of the stale command list.
`index.json` carries the new digest; the front-matter description did not change, so the index
description did not either. The agent and A2A cards and the AI catalog only point at the skill
or the index and needed no change.

Gates:

- `./bin/dev build` — PASS, 0 errors, 0 warnings.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs source/container-apps/web/platform/agent-discovery/markdown-content-negotiation-tests.cs` — PASS, 2 passed:
  - `agent-readiness-tests.cs` (not a standalone runfile, no `#if !JARIBU_MULTI` guard; the dev CLI ran its class `AgentReadiness_.WebServer_Given_` in `web-server-integration-tests`) — passed, including `Agent_Skill_Digests_Should_Match_The_Served_Bytes`.
  - `markdown-content-negotiation-tests.cs` (asserts on `auth.md` and `llms.txt` text) — passed.
- No package reference changed, so no `deps check`. No UI change, so no screenshots.

Redirected template-smoke fix (2026-12-10, PR #790 run 48513944515, Steven's resume note): the
skill again names `~/.config/timewarp/agent-identity/default.pem` as the default key file, which is
the path `tools/agent-identity-cli/services/path-defaults.cs` uses in every generated app. SKILL.md
is now byte-identical to 6f64c743e, so commits 522627fec and 56b773c75 (and with them the round-2
M1 sentence about `--help`) are undone. The rebrand smoke in
`tools/dev-cli/services/template-smoke/template-smoke-brand-surfaces.cs` now allows the
`.config/timewarp/` path prefix (the identity CLI's own config folder), and its Design region says
why. A bare `timewarp` in the same file still fails. The line scan moved into an internal
`BrandMarkLines(text, tokensFile)` so `tests/tools/dev-cli-tests/template-smoke-brand-surfaces-tests.cs`
can pin both cases. `dev-cli-tests.csproj` compiles that file, and its global usings gained
`System.Text.Json.Nodes`. The `timewarp-identity` digest in `index.json` is
`sha256:d89a10eb9d9e38fecca118f54d9b1ae9fc6d48b5f874094a950bb03c7c4aa027`.

- `./bin/dev build` — PASS, 0 errors, 0 warnings.
- `./bin/dev test tests/tools/dev-cli-tests/template-smoke-brand-surfaces-tests.cs tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs` — PASS, 2 passed:
  - `template-smoke-brand-surfaces-tests.cs` (dev-cli-tests project, not a standalone runfile; the dev CLI ran `TemplateSmokeBrandSurfaces_.BrandMarkLines_Given_`) — passed.
  - `agent-readiness-tests.cs` (not a standalone runfile; class `AgentReadiness_.WebServer_Given_`) — passed, digest test included.
- `./bin/dev template-smoke` (default variant, after `self-install` of the changed dev CLI) — PASS; "Rebrand smoke: 25 files scanned, no template brand after a configuration-only rebrand."

### How to validate

Smoke:

```bash
./bin/dev test tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs
f=source/container-apps/web/projects/web-spa/wwwroot/.well-known/agent-skills/timewarp-identity/SKILL.md
echo "sha256:$(sha256sum $f | cut -d' ' -f1)"; grep -A4 '"timewarp-identity"' source/container-apps/web/projects/web-spa/wwwroot/.well-known/agent-skills/index.json
grep -n label $f
grep -n -i timewarp $f
for c in keygen key-id register token whoami demo; do dotnet run tools/agent-identity-cli/agent.cs -- $c --help; done
```

Expect: the test passes; `grep -i timewarp` shows only the `timewarp-identity` name,
`TimeWarp.Identity` / `TimeWarp.Architecture` names, and the `~/.config/timewarp/agent-identity/default.pem`
default key path; `./bin/dev test tests/tools/dev-cli-tests/template-smoke-brand-surfaces-tests.cs`
passes and `./bin/dev template-smoke` prints "no template brand"; the computed digest equals the `timewarp-identity` digest in
`index.json`; `grep label` prints nothing; every option each `--help` prints appears in the
skill's command table, and the skill names no option the CLI lacks.

### Review disposition

- Rounds: 3. Roster: general. Effort: 2 (by-diff 582 lines, turn cap 120).
- Final counts: bug 0 open, 1 fixed (M1), 0 wontfix. Suggestion 0. Nit 0. Final open count: 0.
- Disposition: `clean`. `review/disposition.md`.
- M1 fixed: the skill names `~/.config/timewarp/agent-identity/default.pem` and does not say `--help` prints that path.
- No misread between the implementer restatement and the original task. See `## Learnings`.
- Paths: `review/review-framework.md`, `review/round-3/general.md`, `review/round-3/merged.md`, `review/disposition.md`. Earlier rounds stay.

## Learnings

The implementer restatement matches the original description and checklist: the six CLI commands and their help flags, the openssl and .NET paths, `nickname`, one copy of the tooling text, the digest, and the recorded build and agent-readiness test. The resume notes came after that restatement because CI failed. The first note dropped the key path. Steven's later note keeps `~/.config/timewarp/agent-identity/default.pem` and allows that prefix in the rebrand smoke. Both are later scope, not a misread of the original task.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 0511fd9e-7e34-488a-b820-7aa21c4a87f2, max-turns 500, Done — 2026-12-10T09:16:23Z
- Review oracle round 1: grok, effort 2, roster general, turn cap 120. Session `01a25f3d-5bb6-7ff3-8b46-e2de3b2877be`. 2026-12-10. Disposition clean, 0 open. Artifacts: `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25f3d-5bb6-7ff3-8b46-e2de3b2877be, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-10T09:21:37Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session e0848a17-5141-4ca4-aa37-e45a405db622, max-turns 500, Done — 2026-12-10T09:52:01Z
- Review oracle round 2: grok, effort 2, roster general, turn cap 120. Session `01a25f5d-fa69-7821-a5fa-1b7f1be72a07`. 2026-12-10. Open finding M1. Disposition not closed. Artifacts: `review/round-2/general.md`, `review/round-2/merged.md`.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25f5d-fa69-7821-a5fa-1b7f1be72a07, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-10T09:58:01Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 8a6889ef-ed98-4568-9716-928493ce2a24, max-turns 500, Done — 2026-12-10T10:03:01Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session f958ed07-68be-4796-9e80-1bf87fcae344, max-turns 500, Done — 2026-12-10T10:18:15Z
- Review oracle round 3: grok, effort 2, roster general, turn cap 120. Session `01a25f76-0142-7e71-90e2-7f571b23a53c`. 2026-12-10. Disposition clean, 0 open. M1 fixed. Artifacts: `review/round-3/general.md`, `review/round-3/merged.md`, `review/disposition.md`.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25f76-0142-7e71-90e2-7f571b23a53c, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-10T10:24:11Z

## Parked

2026-12-10 at review: review verdict refused: paths outside the task kitchen: source/container-apps/web/projects/web-spa/wwwroot/.well-known/agent-skills/index.json, source/container-apps/web/projects/web-spa/wwwroot/.well-known/agent-skills/timewarp-identity/SKILL.md, tests/tools/dev-cli-tests/dev-cli-tests.csproj, tests/tools/dev-cli-tests/global-usings.cs, tests/tools/dev-cli-tests/template-smoke-brand-surfaces-tests.cs, tools/dev-cli/services/template-smoke/template-smoke-brand-surfaces.cs; reset task/593-update-the-well-known-timewarp-identity-agent from 1299ce4cbfc285e3743c25752b12d8f301b5b2f1 to 1f0ede82fe47c4cfd6495130ab331292a73db7a0. Round folder: /home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-architecture/task-593-update-the-well-known-timewarp-identity-agent/kanban/in-progress/593-update-the-well-known-timewarp-identity-agent-skill-for-the-591-client-and-cli/review/round-3. Oracle log: /home/steve/.timewarp/ganda/walks/TimeWarpEngineering/timewarp-architecture/593/20261210t100500z/oracle-review-round-3-20261210t101818567z.log.

No failing command output.

## Blocked

2026-12-10: review verdict refused: paths outside the task kitchen: source/container-apps/web/projects/web-spa/wwwroot/.well-known/agent-skills/index.json, source/container-apps/web/projects/web-spa/wwwroot/.well-known/agent-skills/timewarp-identity/SKILL.md, tests/tools/dev-cli-tests/dev-cli-tests.csproj, tests/tools/dev-cli-tests/global-usings.cs, tests/tools/dev-cli-tests/template-smoke-brand-surfaces-tests.cs, tools/dev-cli/services/template-smoke/template-smoke-brand-surfaces.cs; reset task/593-update-the-well-known-timewarp-identity-agent from 1299ce4cbfc285e3743c25752b12d8f301b5b2f1 to 1f0ede82fe47c4cfd6495130ab331292a73db7a0. Round folder: /home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-architecture/task-593-update-the-well-known-timewarp-identity-agent/kanban/in-progress/593-update-the-well-known-timewarp-identity-agent-skill-for-the-591-client-and-cli/review/round-3. Oracle log: /home/steve/.timewarp/ganda/walks/TimeWarpEngineering/timewarp-architecture/593/20261210t100500z/oracle-review-round-3-20261210t101818567z.log.
