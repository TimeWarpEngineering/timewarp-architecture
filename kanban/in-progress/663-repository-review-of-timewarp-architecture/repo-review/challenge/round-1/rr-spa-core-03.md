# RR-spa-core-03 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-core-03 against the review rubric, the finding's evidence, and the cited code. Reading those sources first.

The finding claims a revealed API key is copied into screenshots. I'll read the editor, the screenshot script, and their callers.

RR-spa-core-03 Revise

The revealed key is copied into a capture. The named Feedback button is the wrong control, and Ask's camera stores the PNG until a later send.

Trigger. `ChatTargetEditor.razor:51-52` sets `TextInputType.Text` while `ApiKeyVisible` is true (eye pressed, label "Hide API key"). Fluent UI Blazor 5.1.0 renders that as `type` on `<fluent-text-input>`, and the open shadow template binds the same `type` and `value` onto `<input part="control">`. `screenshot.ts:167-169` masks only `data-no-capture` or an `HTMLInputElement` whose type is `password`. A text input falls through to `copyValue` at line 260, which writes `element.value` onto the clone that becomes the PNG. No component sets `data-no-capture`. Admin → AI and Profile both render this editor when a key can be stored (`AiPage.razor:610`, `ProfilePage.razor:391`). A host-managed or storage-unavailable page has no field. After a successful save the parent clears the key and the field re-masks.

The produced captures of that page are Ask's camera, Ctrl-K Capture screenshot, and an agent `Capture screenshot` (approval, or none in Automatically edit). Feedback's "Capture this page" draws `.twe-page__body` of the Feedback route (`CaptureForFeedback` with an empty selector). That body has no chat-target field. The Feedback path that stores this PNG is "Attach capture of {path}", which uploads `LatestScreenshotCapture` from the page the person left (`FeedbackListPage.razor:33-41` and `:474-481`).

Impact. The PNG contains the pasted key. Ask sends it on the next user message (`ask-screenshot-chat-client.cs:91-92`). An agent capture is returned as image content and `RelayChatClient` sends it as a user-turn image (`relay-chat-client.cs:136-146`). Feedback stores it when that earlier capture is attached. The camera click itself only keeps the PNG locally. The masked password state is a grey box and is outside this claim.

Fix. Put `data-no-capture` on that `FluentTextInput`. Unmatched attributes land on `fluent-text-input`, and `cloneElement` masks the host before it walks the shadow input.

Recurrence. A browser capture after Show API key, asserting the key is absent from the PNG. The existing eye-button test only checks the `type` attribute.

Corrected claim: Violation. A capture of Admin → AI or Profile, taken while a pasted API key is shown, paints that key. The password mask does not apply, and the field has no `data-no-capture`. Trigger (produced): paste a key, click Show API key, then Ask's camera, Ctrl-K Capture screenshot, or an agent Capture screenshot on that page. Feedback stores that PNG only through "Attach capture of {path}", not through "Capture this page". Impact: the PNG goes to the model on the next Ask send or as the agent tool image, and into a feedback attachment when that capture is attached. Fix and recurrence as above.

Status: complete
