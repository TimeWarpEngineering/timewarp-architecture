# Round 1 — general
**Date:** 2026-12-18
**Scope reviewed:** branch `task/635-ai-not-configured-is-a-setup-row-and-the-assistant` vs `master`, against `task.md` and `## Goal (implementer restatement)` in `work.md`. Rubric: `tw-review-standards` Evidence policy and Review rubric. Screenshots under `evidence/` judged as product pages.

## Summary

The change adds a dismissable Admin → Setup row when the in-app assistant is on and the site has no chat target, and a site setting that turns Ask off for everyone. "This is intended" on that row writes `SiteSettings.AssistantEnabled` false instead of storing a dismissed id, which the catalog Design region records. Off hides the app-bar button, the panel, and the Ctrl-K row, and `GetAgentChatConfiguration` and `CompleteAgentChat` answer `urn:timewarp:problem:assistant-off` (409). A caller without `settings.write` gets a plain not-configured message with no command, config key, or secrets id. WebMCP `page_context` and the site-settings page facts carry the assistant's state. The goal restatement matches the task. The recorded build, affected tests, eight-variant template smoke, and audit cover the change. No issues.

## Issues
