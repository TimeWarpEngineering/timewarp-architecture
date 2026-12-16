# Round 1 — merged findings
**Date:** 2026-12-16
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

None.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

Viewed both files under `evidence/`. Judged each as the Admin → AI product page: title against the content, placement, and copy.

- `evidence/admin-ai.png` (1280×900, the test viewport). Nav item AI is selected under Admin. The shell scrolls inside the page, and the test scrolls the new card into view before the shot, so the capture starts at **Whose chat target** rather than the Assistant and Chat target sections above it. Those headings belong on this page. **Answer scope** sits directly under the key-policy block: whose key, then what that key may answer. The description says Ask on the deployment or site chat target answers only about this app and that a person's own chat target is not limited. The select shows "Instructions only (answers only about this app)". The scope text box shows the task 509 scope v2 paragraph, including the Feedback link as prompt text. The status line is "Showing the built-in default." and Reset to default is disabled. The card title matches that content. Nothing overlaps or clips.
- `evidence/admin-ai-own-text.png` (the same card after a save and reload). Title **Answer scope** still matches the body. The box shows "Only help with the counter and the feedback pages of this app." The status line is "Showing this site's own text." Reset to default is enabled. Save answer scope and Save scope text stay with their own fields.
