# Reset the edit mode whenever the assistant panel closes

## Description

Closing the assistant panel is meant to turn "Automatically edit" off. When an administrator turns the assistant off, the panel closes but the mode stays on. Browser agents that use WebMCP read the same mode, so they can keep making changes without the confirmation step, and the person cannot reach the control that turns it off.

Findings: RR-spa-app-03, from the repository review in task 663 (candidate T34).

## Propagation

required

## Evidence

The cited code was read on master at `201bac505` (2026-12-25), and the problem is still there.

- `source/container-apps/web/projects/web-spa/features/application/agent-surface-state/agent-surface-state.close-ask-panel.cs:31-34` resets four values: panel open, panel expanded, composer focus, and edit mode. Its Design region states the rule.
- `source/container-apps/web/projects/web-spa/features/application/agent-surface-state/agent-surface-state.load-assistant-identity.cs:53-57` and `source/container-apps/web/projects/web-spa/features/application/agent-surface-state/agent-surface-state.load-chat-configuration.cs:73-78` close the panel but reset only the first two.
- `source/container-apps/web/projects/web-spa/features/application/agent/catalog-agent-approval.cs:39-41` requires no approval for any tool in the automatic mode.
- `tests/container-apps/web/web-spa-integration-tests/features/application/assistant-off-tests.cs` checks that the panel closes and never checks the mode.

Read first: `kanban/to-do/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/rr-spa-app-03.md`. Each gives the full reasoning and the counterexamples already ruled out.

## Requirements

- One close method on `AgentSurfaceState` performs all four resets. All three handlers call it.
- After the assistant is turned off by either route, the mode is `AskBeforeEditing`. It stays that way when the assistant is turned back on without a page reload.
- State the rule once, on that method, and correct the Design regions of the three handlers.

## Checklist

- [ ] Add the shared close method and use it in the three handlers.
- [ ] In both assistant-off tests, start in `AutomaticallyEdit` with composer focus pending, and assert that all four values are reset.
- [ ] Assert that a WebMCP write asks for approval again after the assistant is turned off.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

Handlers do not dispatch other actions here, so share a method, not an action.

## Session

- Created: 3329121 (2026-12-25)
