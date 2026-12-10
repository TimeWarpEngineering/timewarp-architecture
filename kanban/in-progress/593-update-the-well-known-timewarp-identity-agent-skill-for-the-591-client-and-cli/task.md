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

## Checklist

- [ ] "Preferred tooling" lists the current CLI commands (`keygen`, `key-id`, `register`, `token`,
      `whoami`, `demo` as they exist in `tools/agent-identity-cli`) and the agent options:
      `--json` / `--raw` single-line output, `--key-file -` (key on stdin), `--no-store`.
      Take the flags from the CLI's `--help`, not from memory.
- [ ] A short non-.NET path: generate a P-256 key with openssl and get the key id with
      `key-id` (or the openssl SPKI SHA-256 one-liner from 591's Results), then `register --json`
      and `token --raw`.
- [ ] A short .NET path: `AgentKeyPair` + `AgentIdentityClient` over a caller-owned `HttpClient`
      (register, then token), matching the snippet in `auth.md`.
- [ ] Register body field is `nickname` (591 fixed `label` → `nickname` in `auth.md`); check
      the skill does not say `label`.
- [ ] Wording agrees with `auth.md`; when two say the same thing, keep one and link the other.
- [ ] `index.json` digest updated for the new bytes. Update the `description` only if the
      skill's front-matter description changes, and keep the two identical.
- [ ] `./bin/dev build` clean; `./bin/dev test tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs` passes.

## Notes

- If another file serves or quotes this skill's text (`llms.txt`, `host-discovery/SKILL.md`,
  the AI catalog), check it still agrees.
- The digest is hand-maintained; the test is the guard. A generator is out of scope.
