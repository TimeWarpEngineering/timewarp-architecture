# C# Agent Context Regions — Overview

## Problem

AI agents working interactively ask questions at the prompt and block until the human responds. This is synchronous — it works for one file with one human but doesn't scale. A nightly review agent can't prompt a sleeping human. A design reviewer shouldn't block an implementer. Context loss between sessions means questions asked in one conversation vanish before they're answered.

## Solution

Embed questions directly in source files using `#region Open Questions`. The code file becomes an async, distributed inbox:

- **Async** — the reviewer writes questions and moves on; the answerer finds them when they read the file
- **Co-located** — questions sit next to the code they're about, not in a separate system
- **Tool-agnostic** — any agent, any IDE, any human can read and respond
- **Durable** — survives context resets, session boundaries, and agent swaps
- **Discoverable** — `rg "Open Questions"` finds every file with pending questions across the codebase

## Use Cases

### Nightly Automated Review

A cron-triggered agent reviews the entire codebase overnight. Instead of blocking on human interaction, it writes questions into each file and commits. Contributors find questions in the files they open the next morning.

```csharp
#region Open Questions
// Q1 (2026-02-07, nightly-review): This catch block swallows the exception silently.
//     Was this intentional or should it propagate?
// Q2 (2026-02-07, nightly-review): Method exceeds 80 lines. Consider extracting
//     the validation logic.
#endregion
```

### Interactive Pair Programming

A human and AI work together on a file. The AI has a question about a design choice but doesn't want to block the current task. It records the question; the human answers when ready.

```csharp
#region Open Questions
// Q1 (2026-02-07, claude): Why does this use retry instead of circuit breaker?
// A1 (2026-02-08, steven): Circuit breaker requires shared state across instances;
//     retry is self-contained.
#endregion
```

### Cross-Session Continuity

An agent runs out of context mid-refactor. Before the session ends, it records open questions. The next agent (or the same agent in a new session) reads the file and immediately knows what's unresolved.

```csharp
#region Open Questions
// Q1 (2026-02-07, claude): The interface has 12 methods. Was splitting into
//     IReader/IWriter considered? Stopped mid-refactor due to context limit.
#endregion
```

## Author Tag Convention

The author tag identifies the **process or role**, not the individual model or person:

| Context | Author tag | Why |
|---|---|---|
| Nightly code review | `nightly-review` | Identifies the automated review process |
| Security audit | `security-audit` | Identifies the review lens applied |
| Design review | `design-review` | Distinguishes from code-level feedback |
| Interactive AI session | `claude`, `copilot` | Identifies the tool in use |
| Human contributor | Name or handle | `steven`, `joe` |

The reader doesn't need to know which model version ran. They need to know **what kind of review produced the question** and **who to ask for clarification**.

## Why Not GitHub Code Reviews?

GitHub PRs are the right tool for review-before-merge. But for broad, automated, codebase-wide review:

- PRs require a branch diff — nightly review covers the whole codebase, not a diff
- PR comments require fetching through the GitHub API — file regions require only reading the file
- PR comments live in GitHub's UI — file regions live where you code
- PR threads can grow stale in a separate system — file regions stay visible until resolved

The two approaches complement each other. PR reviews gate merges. File-level questions improve code quality continuously.

## Lifecycle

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
