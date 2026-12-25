# RR-spa-app-09 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-app-09 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding claims unused public members and a duplicated dirty-form rule. I'll check those claims against the cited sources.

The finding names five members. I'll check each caller, the dirty-form duplication, and whether the stated impact matches the code.

RR-spa-app-09 Uphold

The five locations match the code, the callers match the evidence, and the fix is the deletion the code supports.

`RememberPageSurfaceActionSet` (`agent-surface-state.remember-page-surface.cs:17-41`) is a public action. Its only senders are the three calls in `catalog-agent-feedback-page-context-tests.cs:141`, `:195`, and `:225`. `SyncWebMcp` writes the same two fields itself (`agent-surface-state.sync-web-mcp.cs:38-39`). `page_context` uses that copy when the live walk is empty and the path matches (`page-agent-context.cs:258-267`). The action has required constructor arguments, so the palette drops it (`command-palette-roster.cs:17-18`, `:194-197`), and it has no `ActionVisibility.Agent`. It is still an unguarded second writer of the text agents read. `ApplicationState.Initialize` is the existing test-only seam (`application-state.debug.cs:14-18`): `ThrowIfNotTestAssembly` blocks a production caller. The tests can seed through that shape and keep the null-clears-both-fields assignment.

`CatalogAgentToolSet.SelectAsync` without `AgentEditMode` (`catalog-agent-tool-set.cs:36-51`) hardcodes `AskBeforeEditing`. Every product caller passes the mode: `web-mcp-dispatcher.cs:320-327`, `web-mcp-publisher.cs:81-88`, `ask-agent-session.cs:201-208`, and `catalog-agent-functions.cs:408-415`. The short form is only in integration tests (`catalog-agent-tests.cs`, `catalog-agent-test-fixture.cs`, `catalog-agent-navigation-tests.cs`, `catalog-agent-screenshot-tests.cs`, `navigation-destinations-tests.cs`, `navigation-destinations-test-fixture.cs`, `ask-rejection-tests.cs`). Those tests assert the ask-before-editing approval bit. A later product caller of the short form would keep requiring approval after the person chose Automatically edit, because the overload never reads `AgentSurfaceState.AgentEditMode`.

The short `FindOfferedAsync` (`catalog-agent-tool-set.cs:176-194`) has no caller. Both product sites pass the mode (`web-mcp-dispatcher.cs:392-400`, `catalog-agent-functions.cs:142-150`). The static `CatalogToolName.Resolve` (`catalog-tool-name.cs:113-114`) has no caller. Product and tests use `CatalogToolName.Resolver` (`web-mcp-dispatcher.cs:339-340`, `ask-agent-session.cs:115`, `agent-approval-focus.cs:32`, `catalog-agent-tool-name-tests.cs:72` and `:121`).

`FormDirtyFlip` states the rule and says `FormPrefillScope` repeats it (`form-dirty-flip.cs:6-8`): the first clean observation does not dispatch, a repeat does not dispatch, and a throw leaves the previous bit. `ReportDirtyFlipAsync` (`FormPrefillScope.razor:290-319`) is that rule, plus the interactive, ready, and model guards at `:292-295`. The profile, role, principal, feedback, and AI pages already call `FormDirtyFlip.ReportAsync`. `DraftRenderPass` does not re-enter the pass during the await (`draft-render-pass.cs:30-33`), so assigning the returned bit after `SetFormDirty` returns has the same end state as the current assign-then-restore. The extra guards stay in the component, ahead of the call.

These files sit under `source/container-apps/web/`, which generation ships when `web` is on (the default). `template.json:107-109` drops that tree only for `!web`. The trigger is produced. Deleting the two uncalled methods and the short `SelectAsync`, passing the mode from the tests, seeding page text through a test-only method, and calling `FormDirtyFlip` from `FormPrefillScope` removes the duplicate writers.

ORACLE_RESULT: Done

Status: complete
