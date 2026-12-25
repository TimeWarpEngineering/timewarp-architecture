# RR-spa-features-07 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-features-07 against the review standard, the finding's evidence, and the cited code.

The finding turns on whether leaving the page disposes the one shared hub connection. I'll check that lifetime in the SignalR client and the page base.

RR-spa-features-07 Uphold

The chat page disposes the one app-lifetime hub connection, and the next visit starts that same disposed connection.

`program.cs:214` registers `ChatHubConnection` with `AddScoped`. This host is `WebAssemblyHost` (`program.cs:83`–`105`) and never creates another scope, so that one instance lives for the browser session. `ChatPage` (`[Page("/Chat")]`, developer policy, navigable) connects it in `OnInitializedAsync` (`ChatPage.razor:15`–`17`). Leaving the page is the Blazor `IAsyncDisposable` path: `BaseComponent.DisposeAsync` (`base-component.cs:26`–`36`) calls `Dispose`, and `ChatPage.Dispose` (`ChatPage.razor:45`–`49`) calls `ChatHubConnection.Dispose`. `TimeWarpStateComponent.Dispose` is the virtual `IDisposable` implementation that override binds to.

`ChatHubConnection.Dispose` (`chat-hub-connection.cs:61`–`63`) blocks on `HubConnection.DisposeAsync`. In SignalR client 11.0.1, `DisposeAsync` calls `StopAsyncCore(disposing: true)`, which sets `_disposed = true` before it waits for the receive loop to end. `StartAsync` calls `CheckDisposed()` first and throws `ObjectDisposedException` once that flag is set. `StopAsync` (the existing `DisconnectAsync`) does not set the flag; the page does not call it. The next page is a new component with the same injected instance, so `OnInitializedAsync` hits `StartAsync` on the disposed connection.

The trigger is produced: open Chat, open another page, come back. The page is in every generated app. The impact holds: chat does not connect again until the app is reloaded. No caller, test, or second registration builds a new `HubConnection` for that return visit.

The `GetResult` note is labeled a hypothesis and is not required for the failure. On the idle path the connection lock is free, so `WaitAsync` completes synchronously and `_disposed` is already set before the incomplete stop. A blocking wait on the browser thread then throws `PlatformNotSupportedException` (`Thread.AssureBlockingPossible`). That throw does not clear the flag, so the return visit still fails.

The remedy matches the code. `DisconnectAsync` / `StopAsync` on leave leaves the shared connection restartable and disposes it with the host, or the page can own a new connection and dispose it with `DisposeAsync` instead of `GetResult`. Both remove the second-visit failure. A browser test that opens the page twice would lock the fix.

Status: complete
