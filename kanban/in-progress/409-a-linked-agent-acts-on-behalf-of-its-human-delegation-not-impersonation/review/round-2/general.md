# Round 2 — general
**Date:** 2026-12-18
**Scope reviewed:** fix delta `95488e82a..3213f44d9` (review round 1 M1 and M2), the code that delta reaches, `task.md`, `work.md` `## Goal (implementer restatement)` and `## Results` (including the fix-pass record), and the three evidence screenshots. Prior round files were not edited.

Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

The fix pass closes both round-1 bugs. A delegated download now goes through `CallerPermissionCheck`, which sends a delegated caller to `DelegatedPermissionEvaluator` (the human's permissions ∩ the live grant − never-delegable) before any role or scope fallback. Own-file reads also require `feedback.file.self`. Contracts whose policy is a delegable permission, and the hand-written avatar and attachment endpoints, accept `SessionOrAgentToken`. `GetProfile` stays anonymous; the accessor reads a delegated bearer there and the handler returns 403 without `profile.read`. The recorded fix-pass build, targeted tests, and audit cover that delta. No gate was re-run.

The restatement still matches the task. One Design sentence in a file this delta edited still says the opposite of the scheme it now sets.

## Issues

### Issue 1 — Severity: nit
- File: source/container-apps/web/features/profile/delete-profile-avatar/delete-profile-avatar-contracts.cs:8
- Description: Opportunity. Design drift in a file this delta edited. Trigger: the attribute is `SessionOrAgentToken` (`delete-profile-avatar-contracts.cs:17`) while the Design region still says "No agent-token scheme: this is the human profile write." Impact: the region is the file's intent record, so a later edit can drop the agent scheme and a delegated `profile.write` grant can no longer delete the human's avatar. The same class of leftover sentence is `add-feedback-note-contracts.cs:7`, which still says `ReplyToFeedback` stays on the human schemes; `reply-to-feedback-contracts.cs:18` is `SessionOrAgentToken`. The behavior of both contracts is the one M2 asked for.
- Suggestion: Replace those two sentences with the route decision (human sessions and the agent token, policy unchanged). Do not remove the agent scheme.
- Status: open
