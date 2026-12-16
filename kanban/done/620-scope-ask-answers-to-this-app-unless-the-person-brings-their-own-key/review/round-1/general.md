# Round 1 — general
**Date:** 2026-12-16
**Scope reviewed:** branch `task/620-scope-ask-answers-to-this-app-unless-the-person` vs `master`, the code it reaches (relay, site settings, Admin → AI, contracts), the recorded `## Results` and `### How to validate`, and the evidence screenshots. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

Ask on a host or site key now gets the task 509 scope v2 text (or the admin's stored text) inserted after the shared identity sentence, and a client `system` turn on that path is a 400. A `User` origin, `Off`, and `None` leave the client text alone. `AssistantScopeMode` zero is `InstructionsOnly`, empty stored text means `ScopeInstructionsRules.Default`, and Admin → AI saves the mode and the text through two settings commands. The recorded build, template-smoke, and targeted tests cover that change. The live hello-world harness did not run because the xAI key returns 403; `task.md` allows recording that, and the checklist item stays open. No correctness defect in the diff or on the AI page shots.
