# Turn the comment rule on for tools, then repo-wide

## Description

### Summary

Make `tools/` clean, then turn TWA0053 and TWA0054 on at the root and delete the per-area
sections.

### Why

> Decision, Steven 2026-12-02: in C#, a comment is allowed only inside a file's Purpose,
> Design or Open Questions region. The rule is absolute. `///` XML doc comments are not an
> exception, in packed libraries or anywhere else. Text that a tool consumes (OpenAPI, CLI
> help, MCP tool lists) lives in an attribute, so there is one source of truth. Steven:
> "We don't want two sources of truth, we only want one." "yes make it absolute".
> The reader we optimize for is an agent that has the source. Purpose and Design say what a
> file is for and why it is the way it is. A comment beside a line is checked by nothing and
> can only match the code or be wrong.
See the parent 562.

### What

- Strip `tools/` following the parent's handling list: about 1,080 `///` lines and 180 `//`
  lines outside regions in 161 files.
- Set both rules to warning at the root of `.editorconfig` and remove the per-area sections
  562-003, 562-004 and 562-005 added.
- Fix whatever the root setting newly reports (for example `timewarp-templates/` and any
  `.cs` outside the areas above).
- `tools/` has its own analyzer wiring (`tools/Directory.Build.props` silences diagnostics for
  package content files). Confirm the rules run on `tools/` source and not on package content.
- State the rule in `AGENTS.md` Hard rules in one line, naming TWA0053 and TWA0054.
- After editing `tools/dev-cli`, gate with a fresh dev binary (self-install or the runfile),
  not a stale `./bin/dev`.

## Checklist

- [ ] Both rules are warnings at the root, with no per-area sections left
- [ ] The whole repo builds with 0 warnings
- [ ] `AGENTS.md` names the rule
- [ ] `dev build`; `dev template-smoke --matrix` passes

## Depends on

- 562-004
- 562-005

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-02)
