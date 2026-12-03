# Turn the comment rule on for tests

## Description

### Summary

Make `tests/` clean with TWA0053 and TWA0054 at warning.

### Why

> Decision, Steven 2026-12-02: in C#, a comment is allowed only inside a file's Purpose,
> Design or Open Questions region. The rule is absolute. `///` XML doc comments are not an
> exception, in packed libraries or anywhere else. Text that a tool consumes (OpenAPI, CLI
> help, MCP tool lists) lives in an attribute, so there is one source of truth. Steven:
> "We don't want two sources of truth, we only want one." "yes make it absolute".
> The reader we optimize for is an agent that has the source. Purpose and Design say what a
> file is for and why it is the way it is. A comment beside a line is checked by nothing and
> can only match the code or be wrong.
See the parent 562. A test's name says what it proves, so a doc comment above
it and Arrange / Act / Assert markers add nothing.

### What

- Add `tests` to the path sections that turn both rules on.
- Strip following the parent's handling list: about 600 `///` lines and 1,540 `//` lines
  outside regions in 615 files.
- Some tests read source or docs as text. Find any assertion that depends on a comment this
  task removes, and fix the assertion to check structure, not comment text.
- A comment that explains why a test is shaped oddly (a host lane, an ordering constraint)
  goes in that file's Design region.

## Checklist

- [ ] Both rules are warnings in `tests`
- [ ] No test asserts on comment text that was removed
- [ ] `dev build` 0 warnings; the affected test projects pass

## Depends on

- 562-003

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-02)
