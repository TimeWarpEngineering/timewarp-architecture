# RR-spa-core-04 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-core-04 against the review standard, the finding's evidence, and the cited code.

The finding is a double-bind race in `Drawer`. I'll read the script, the bind helper, and how the drawer is opened.

The race depends on whether Blazor can re-enter `OnAfterRenderAsync` while `BindAsync` is still awaiting. I'll check that runtime and the close-count logic.

RR-spa-core-04 Uphold

Trigger and the double bind hold on master. `Drawer.razor` enters the bind when `Handle` is null (line 92) and assigns `Handle` only after `DrawerJsModule.BindAsync` returns (line 116). `BindAsync` awaits `import("./js/features/drawer.js")` before `Bind` (`drawer-js-module.cs:36-37`). `ComponentBase` has no reentrancy guard: `IHandleAfterRender.OnAfterRenderAsync` always calls `OnAfterRenderAsync` again, and the renderer starts that work with `_ = InvokeRenderCompletedCalls` and does not wait for it. A second interactive render during that import, including `IsOpen` flipping when the person opens the drawer, passes the null check and calls `Bind` again. Prerender does not do this: a non-interactive render returns at line 87.

Each `Bind` adds its own `cancel`, `click`, `keydown`, and `close` listeners and its own `pendingModuleClose` (`drawer.ts:40-42` and `157-160`). The later assignment drops the first `IJSObjectReference` without `Dispose`, so those listeners stay. `DisposeAsync` disposes only the handle still in the field (lines 136-139). Both closures share one `DotNetObjectReference`, so both call the same `RequestClose`.

The close that C# still owns is the handle assigned last. That closure counts the close. The earlier closure's `pendingModuleClose` stays 0, so its `close` listener forwards `RequestClose`. The evidence sentence that "the second one does not recognise the first one's close" has the two bindings swapped. The effect is the one stated. Escape runs `onCancel` once per listener, so `OnClose` runs twice before the module close, and the orphaned listener adds one more `OnClose` after that close and after every later module close. `dialog.close()` queues that event, so a drawer opened again before the extra `RequestClose` is delivered closes again. `Show` and `Close` no-op when the dialog is already in that state, which does not remove the extra listener.

The remedy fits. Keep one bind task in a field and have later renders await that same task. Clear the field if the task faults, so a failed import can still be retried. The current `catch` leaves `Handle` null and the next render tries again.

Status: complete
