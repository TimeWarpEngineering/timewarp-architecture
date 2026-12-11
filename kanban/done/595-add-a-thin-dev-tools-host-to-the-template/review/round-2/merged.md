# Round 2 — merged findings
**Date:** 2026-12-11
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Prior rounds

Round 1 raised no findings. Re-read of the host, the AppHost run-mode wiring, and the publish and ingress tests still matches that round. No `M#` ids to carry.

## Issues

No issues.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

- `kanban/in-progress/595-add-a-thin-dev-tools-host-to-the-template/evidence/dev-tools-host-about.png` — viewed. The page is the DevTools shell. The header title is "TimeWarp DevTools", the only navigation entry is "About", and the content heading is "About TimeWarp DevTools", so the title, the navigation, and the body name the same page. The body is the About plugin: "Shell version 1.0.0-beta.4" and one table row, id `about`, name About, assembly `TimeWarp.DevTools.Shell`, version `1.0.0-beta.4`, which matches the Shell pin. Under the table, "The same list as JSON" links to `/devtools/plugins`. "Theme: System" sits in the header. There is no second plugin and no sign-in chrome. Placement is the shell's header, left navigation, and main column, with empty space under a short table. The copy matches the content. Results say this shot is the host run on its build output with the interactive circuit connected. The Aspire resource start is the recorded ingress smoke (`data-qa="about"`).
