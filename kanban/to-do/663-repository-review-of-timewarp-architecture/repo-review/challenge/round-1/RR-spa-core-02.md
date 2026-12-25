# RR-spa-core-02 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-core-02 against the review standard, the finding, and the cited code. Reading those sources first.

The finding claims `page_context` misses Fluent buttons and fields. I'll read the challenge rules and the cited walk next.

RR-spa-core-02 Uphold

Trigger and location hold on master. `page-surface.ts:78` lists a control only when `tagName` is `BUTTON` or the `role` attribute is `button`. `page-surface.ts:91` collects fields with `form.querySelectorAll("input, textarea, select")`. `page_context` walks `.twe-page__body` (`page-agent-context.cs:63`). On Admin → AI, `AiPage.razor:624` is a `FluentButton` whose text is "Save chat target" and which sets no `Title`. Endpoint, API key, and Model are `FluentTextInput` hosts with `Name` and `AriaLabel` (`ChatTargetEditor.razor:156-220`), inside an `EditForm`. Profile renders the same save button and fields when a personal target can be stored (`ProfilePage.razor:405-409`).

The Fluent UI Blazor 5.1.0 button renders `<fluent-button>` and writes the `role` attribute only when `Title` is non-empty. The control's own script sets `elementInternals.role` to `button` and its open shadow template is a slot inside a `span`, so the walk never sees a `BUTTON` element. `getAttribute("role")` does not read the internal role. Of 157 `FluentButton` usages, 134 set no `Title`, so they are skipped. The 23 that set `Title` are icon buttons. `textOf` reads light-DOM text only, `pushText` drops an empty string, and the walk never reads `aria-label` or `title`. The eye button in the API key field is that case (`ChatTargetEditor.razor:182-192`). Six native `<button>` elements in tabs, the segmented control, the period stepper, role cards, and the user card are listed. They are not most of the page buttons.

`querySelectorAll` does not enter an open shadow root. The registry is `prefix:"fluent", shadowRootMode:"open"`. `fluent-text-input` and `fluent-textarea` keep the real control in that root. The Razor host carries `name` and `aria-label`. Pages contain 23 `FluentTextInput`s and one `FluentTextArea`, and no native text input. The chat-target `EditForm` is therefore stored with an empty `fields` array, and "Save chat target" is absent from `buttons`. Visible labels can still appear in the summary, which stops at 2,000 characters (`page-surface.ts:6-8`, `page-agent-context.cs:16-17`). Site-settings page facts do not carry the endpoint, model, or key. The redaction test builds only native `<button>` and `<input>` (`page-context-redaction-playwright-tests.cs:93` and `:103`). Its shadow fixture contains headings only.

The remedy fits. Treat `FLUENT-BUTTON` as a button and, when it has no text, use `aria-label` or `title`. Those hosts are already in the walk. For fields, read `name` or `aria-label` from the `fluent-text-input` and `fluent-textarea` hosts in the form. The inner textarea does not receive `name`. The inner text input does, but the host already has it, so the form does not have to reach through the shadow root.

ORACLE_RESULT: Done

Status: complete
