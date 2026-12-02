---
name: tw-agent-context-regions
description: >-
  **TIMEWARP SKILL** — embed and maintain per-file agent context in source files: Purpose, Design,
  and Open Questions regions. Invoke when creating a non-trivial source file, editing a file that
  has context regions, or asking/answering questions asynchronously in code.
  WHEN: "Add Purpose and Design regions to this file", "Answer the open questions in this file",
  "Record a design question for the maintainer", "Backfill context regions across a project".
when-to-use: >
  region Purpose, region Design, Open Questions, agent context, file context, design rationale,
  backfill regions, answer question in code, Q&A in source
---

# Agent Context Regions

Embed context for agents and humans directly in source files. Context is local, stays in sync
with code, collapses in IDEs, and costs tokens only when the file is read.

## The three regions

At the **top of the file**, before the namespace declaration:

```csharp
#region Purpose
// One-line description of what this file/class does
#endregion

#region Design
// Key design decisions and rationale
// Constraints and dependencies
// Why certain approaches were chosen
#endregion

#region Open Questions
// Q1 (YYYY-MM-DD, author): question text
// A1 (YYYY-MM-DD, author): answer text
#endregion
```

- **Purpose** — what this file is for. One line.
- **Design** — the *why*: decisions, constraints, rejected alternatives. 5–10 lines max.
- **Open Questions** — an async inbox: reviewers write questions instead of blocking; the next
  reader (human or agent) answers. Only present while questions exist.

In languages without `#region`, use the same headers in comment blocks
(`// #region Purpose … // #endregion` in TypeScript, `@* … *@` in razor).

## The maintenance rule

**Regions are part of the change, not decoration.**

- **Editing a file that has regions:** reconcile them with your change before finishing. A Design
  region that describes the old approach is a bug you just introduced.
- **Creating a file:** add `Purpose` at creation — the rationale is never clearer than at the
  moment of writing. Add `Design` where there are genuine decisions to record.
- **Answering a question:** implement the answer in code when possible, then remove the Q&A pair.
  Promote architecturally significant answers into `#region Design`.

**Purpose is universal — no triviality exemption.** A "non-trivial file" threshold misclassifies
in both directions; instead, trivial files (assembly markers, global usings, dead-code reference
files) satisfy the rule with one honest line ("Marker type providing a typed reference to this
assembly.", "Commented-out entity sketch kept as reference."). Only **generated code** is exempt.
`Design` is judgment: add it where decisions exist, never manufacture it. The
timewarp-architecture template enforces Purpose presence at build time (**TWA0004**).

why: timewarp-architecture task 560 review M1 (2026-12-02)

## Open Questions format

- Question: `// Q# (YYYY-MM-DD, author): text` — answer: `// A# (YYYY-MM-DD, author): text`
- Multi-line: indent continuation with 4 extra spaces.
- The author tag names the **process or role**, not the model version: `nightly-review`,
  `security-audit`, `design-review`, `claude`, or a human's handle.
- Find every pending question in a codebase: `rg "#region Open Questions"`.

### Lifecycle

```
Contributor asks ──► Q added (unanswered)
                        │
Contributor answers ──► A added inline
                        │
Code updated ──────────► Q&A removed
                        │
                        ├── Decision significant? ──► Move to #region Design
                        └── Routine? ──► Delete entirely (git has history)
```

## Writing quality

- Focus on **why**, not what — the code already says what.
- Be concise: Purpose 1 line, Design 5–10 lines.
- No temporal language ("currently", "for now") — state constraints and decisions timelessly.
- A region that restates the class name adds noise; delete it or say something the code can't.

See [overview.md](overview.md) for the async-inbox rationale and use cases (nightly review,
cross-session continuity, non-blocking pair programming).

## Related skills

- `tw-csharp` — formatting/naming conventions for the code around the regions
