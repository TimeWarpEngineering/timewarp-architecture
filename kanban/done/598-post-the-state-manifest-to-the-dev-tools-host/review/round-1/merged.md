# Round 1 — merged findings
**Date:** 2026-12-12
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

None. The publisher registration sits inside the existing Development + endpoint guard, the
tests cover all three guard cases and the non-empty `web-spa` manifest, and the implementer
record shows a clean build and 4 passing tests. See `general.md` for the checks made.

## Evidence

- `evidence/state-manifest.png` — viewed. The page is the TimeWarp DevTools State inspector at
  `/state`. Title "TimeWarp DevTools" and the State nav item match the content. The Manifest
  panel heading "Declared states" sits above the `Web.Spa` assembly group, which lists
  `ChatTargetState` (ClearChatTarget, FetchChatTarget, SetChatTarget) and `FeedbackAdminState`
  with its actions, each marked `tracked`. The action log beside it is filled with prerender
  server rows, so the Action log still works. Copy is clear. Long fully-qualified parameter types
  are clipped at the panel edge; that is the DevTools host UI, outside this repo.

## Duplicates / conflicts

- None (single reviewer).
