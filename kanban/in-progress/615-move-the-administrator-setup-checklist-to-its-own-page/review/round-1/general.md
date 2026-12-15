# Round 1 — general
**Date:** 2026-12-15
**Scope reviewed:** branch `task/615-move-the-administrator-setup-checklist-to-its-own` vs `master`, the code the checklist reaches (catalog, mark handler, Get/Update site settings, Setup and Authentication pages, agent facts, `auth.md`), and the two evidence screenshots. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

`/Admin/Setup` is a `settings.write` page at admin nav order 0. It renders the server checklist: a linked sentence per row, "This is intended" only when the item is dismissable, and "Nothing is waiting." when the list is empty. `/Admin/Authentication` no longer renders the checklist. The six catalog rows stay dismissable, keep their sentences and conditions, and point at `/Admin/Authentication` plus the existing control ids. `MarkIntended` returns 400 `Cannot be marked intended` for a row that is not dismissable and does not store the id. The implementer restatement matches the task. The recorded build, targeted tests, and template-smoke cover the change. No issue.

## Issues
