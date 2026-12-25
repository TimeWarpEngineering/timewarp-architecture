# RR-spa-core-05 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-core-05 against the review standards, the finding's evidence, and the cited code.

The finding is labeled constructed. I'll check the nesting throw, who calls parse, and whether that input is something the product already accepts.

RR-spa-core-05 Uphold

Trigger stays constructed. Markdig 1.8.0, the pin in `Directory.Packages.props`, defaults `MaximumNestingDepth` to 128 (`ThrowHelper.DefaultDepthLimit`). `SafeMarkdownPolicy` builds `new MarkdownPipelineBuilder().DisableHtml().Build()` and `Parse` forwards straight to `Markdown.Parse` (`safe-markdown-policy.cs:20-22`). During inline processing, `MarkdownParser.ProcessInlines` calls `ThrowHelper.CheckDepthLimit`, which throws `ArgumentException` ("Markdown elements in the input are too deeply nested - depth limit exceeded") once the container stack passes 128. Block-span updates use the separate large limit, 10240, so 200 quotes die on the 128 check, not that one. Two hundred nested quotes or list items is a valid witness. Two hundred nested emphasis marks or brackets are inline and do not take that path, which is why those parsed. The storable case is the one the finding names: 128 `>` markers and a word is about 130 characters. `IFeedbackItemDetails.MaxBodyLength` is 8000, and the submit validator only checks non-empty and that length. No fixture, walk, or stored item in this repo is that body, so the constructed label matches the standard.

Impact holds for every page that renders the text through this parser. With attachments, `FeedbackBody.OnParametersSet` calls `ReferencedSources`, which calls `Parse` (`FeedbackBody.razor:40-42`), so `FeedbackItemPage` and `FeedbackAdminItemPage` fail before paint. With none, that call returns early and `SafeMarkdown.BuildRenderTree` still calls `Parse` (`safe-markdown.cs:61`). Assistant Ask text uses that same call (`AgentAsk.razor:693`). User turns and activity rows are plain text (`@text.RawText`, `<p>@entry.Body</p>`), so they are outside the claim. Nothing under `source/` is an `ErrorBoundary`. An escaped render exception is the app error UI in `App.razor`. The item page does not finish rendering.

The remedy is the small one. Both call sites go through `Parse`, and no caller wants the throw. Catching it there and returning one plain paragraph keeps the page up. The body shows as source text, and attachment links in it are not detected, so those files also appear in the list. Raising `MaximumNestingDepth` only moves the failure: `RenderBlocks` recurses per container. A test that renders 200 nested quotes and expects a paragraph is the right recurrence check.

Status: complete
