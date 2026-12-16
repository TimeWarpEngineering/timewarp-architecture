# Work: 620 Scope Ask answers to this app unless the person brings their own key

## Goal (implementer restatement)

When Ask runs on the host key (`AI:ApiKey`) or the site chat target, the site pays, so the relay
must keep the model on this app: it adds a scope paragraph to the instructions the model gets,
and it refuses a client-sent `system` turn so a caller cannot replace those rules. When the turn
runs on the person's own key (`ChatTargetOrigin.User`), nothing changes. An administrator can
turn the scope off or edit its text on Admin → AI; zero (`InstructionsOnly`) is the protected
default, and an empty stored text means the built-in default (task 509's scope v2 text).

Acceptance:

- `AssistantScopeMode` (`InstructionsOnly = 0`, `Off = 1`) in `TimeWarp.Identity`; undefined
  values rejected.
- `SiteSettings.ScopeMode` / `ScopeInstructions` (trimmed, empty = default),
  `ScopeInstructionsRules` (`MaxLength` 2,000, `AssistantNameRules`' plain-text rule, `Default`),
  `SetScopeMode` / `SetScopeInstructions`; EF columns with defaults `0` and `''` and a migration.
- `UpdateAssistantScopeMode` and `UpdateAssistantScopeInstructions` commands (routes, operation
  ids, `SettingsWrite`, Version 409, validators, `I…Details`, serialization tests);
  `GetSiteSettings.Response` carries the mode, the text and the default text.
- Relay: Host/Site + `InstructionsOnly` inserts the effective scope text right after the identity
  sentence (or prepends it when the client text does not start with it), after the 8,000-char
  client check; `User`, `Off`, and `None` send the client text unchanged. A scoped turn with a
  client `system` role is a 400 with our own problem text.
- Admin → AI: an Answer scope card (mode select, multiline text showing the default when stored
  text is empty, Reset to default), each field saved through its own `SiteSettingsState` action
  set listed in `[Page(AgentActions = ...)]` so the prefill tools cover both.
- Jaribu tests for all of the above; the hello-world prompt on a Host/Site turn gets no C#
  (task 509 harness re-run with the exact relay text when `XAI_API_KEY` is available).
