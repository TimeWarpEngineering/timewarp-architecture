# RR-spa-app-05 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-app-05 against the review standard, the finding text, and the cited code.

The finding claims overlapping agent calls can swap results through one shared outcome slot. I'll read that code and the callers that use it.

RR-spa-app-05 Revise

The shared slot is real. `AgentCallOutcome` is one circuit-scoped object (`program.cs:202`) with one `Result` (`agent-call-outcome.cs:16`). `WebMcpDispatcher.InvokeTool` and `CatalogAgentFunction.InvokeCoreAsync` both clear it, await `Execute`, then read it (`web-mcp-dispatcher.cs:252-254`, `catalog-agent-functions.cs:277-281`). `web-mcp.ts:121-123` calls `InvokeTool` with no queue, and read-only tools skip `WebMcpApprovalGate` (`web-mcp-dispatcher.cs:179`, `catalog-agent-approval.cs:21-34`). In Components 11.0.1, `RendererSynchronizationContext.Post` chains work with `ForceYielding`, so the clear, the handler’s `Set`, and the caller’s read are separate turns. A later `Set` or `Clear` in that gap is what the caller returns. Impact stands: the payload is the same person’s, under the wrong tool name, or null.

The named trigger does not do that. `ListMyFeedback` and `OpenFeedback` are both `FeedbackState` handlers. `ApiHandler` holds one semaphore per state through `GetResponse` and releases it before `HandleSuccess` (`api-handler.cs:6-11`, `68-96`). A second feedback call that has reached `Execute` waits there. Its turn after the release starts its own request and yields before `Set` (`list-my-feedback.cs:64`, `open-feedback.cs:72`). The first caller’s read is already queued ahead of that `Set`. A click that dispatches the same state action waits on the same semaphore.

The overlap that fails is a second caller on another state. `CaptureScreenshot` writes the same slot from `ScreenshotState` (`screenshot-state.capture-screenshot.cs:118`) and is offered on every page. In Automatically edit it skips approval (`catalog-agent-approval.cs:36-44`). `Credentials.FetchCredentials` is read-only, so it skips the gate on Settings, and its handler never calls `Set` (`credentials-state.fetch-credentials.cs:58-65`) while the dispatcher still clears and reads the slot. Either call in flight with a feedback call can leave both reads on the screenshot payload, the feedback payload under the credentials tool, or null. A palette click that captures a screenshot during a feedback tool call uses that same gap.

Corrected claim: overlapping agent calls share one circuit-scoped outcome, so a call can return another call’s payload or nothing. Give each call its own holder for the length of `Execute` (an `AsyncLocal` set before the call, or the result returned by `Execute`). Handlers write that holder. A dispatch with no holder, including a human click, must leave it untouched. The regression test overlaps a feedback call with a screenshot call. Two feedback calls alone stay serialized by the state semaphore.

Status: complete
