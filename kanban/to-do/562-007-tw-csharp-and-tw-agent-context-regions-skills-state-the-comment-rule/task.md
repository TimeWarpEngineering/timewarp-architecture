# tw-csharp and tw-agent-context-regions skills state the comment rule

## Description

Change the two shared skills in `skills/` to state the comment rule that task 562 adopts.

> Decision, Steven 2026-12-02: in C#, a comment is allowed only inside a file's Purpose,
> Design or Open Questions region. The rule is absolute. `///` XML doc comments are not an
> exception, in packed libraries or anywhere else. Text that a tool consumes (OpenAPI, CLI
> help, MCP tool lists) lives in an attribute, so there is one source of truth.

Enforcement is two analyzer rules in TimeWarp.SourceGenerators: TWA0053, a comment outside
the regions, and TWA0054, a task number or since/until dating inside them
(timewarp-source-generators task 048, done). The skills are where an agent learns what to
write in place of a comment.

This card replaces timewarp-flow task 237. That card named `skills/tw-csharp/` and
`skills/tw-agent-context-regions/` in timewarp-flow. timewarp-flow task 235 (PR #214)
deleted those copies; this repo's `skills/` is now the source.

## Requirements

- **`skills/tw-csharp/SKILL.md`.** Replace the `## XML documentation` guidance with the
  rule: no `///`, no comments outside the regions. Text a tool consumes goes in an
  attribute (`[Operation]` for an operation, `[Description]` for a contract property).
  Update the frontmatter description, which still lists XML docs.
- **`skills/tw-agent-context-regions/SKILL.md`.** State where each kind of comment goes:
  - what the file is for: Purpose
  - why the code is the way it is, including a constraint on one member: Design, naming
    the member
  - a guard ("do not simplify this, it breaks X"): a test or an analyzer that fails when
    the code is simplified; Design only when a check is not practical
  - something undecided, including a TODO: Open Questions
  - history, task numbers, "since N": nowhere; git blame leads to the commit, the PR and
    the task
  - a restatement of the code: nowhere; the names carry it
- Both skills name TWA0053 and TWA0054 and say they are off until a repo turns them on.
- Skills are public: no client names, no past-tense history, no pointer to a private task
  tracker in the skill text.
- The skill lint this repo runs (vally) passes for both skills, and the template smoke
  check that lists required skill files still passes.

## Checklist

- [ ] `tw-csharp` states the rule and the attribute homes, with the XML docs guidance removed
- [ ] `tw-agent-context-regions` has the where-it-goes list
- [ ] Both name TWA0053 and TWA0054
- [ ] Skill lint passes
- [ ] Template smoke check passes

## Session

- Created: 7e5bd0ca-971e-46b6-b4d5-aa8f9341e11b (2026-12-03), from a timewarp-flow groom session

## Notes

- Refiled from timewarp-flow task 237, which is archived there. Steven 2026-12-03:
  "do the 237/238 cleanup".
- The parent's "Depends on (other repos)" list still names timewarp-flow task 237. This
  card is that work.
- Not a blocker for 562-002 through 562-006.
