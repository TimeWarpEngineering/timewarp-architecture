# RR-authz-11 by grok-4.7 (reviewer-grok)

I'll judge only RR-authz-11 against the review standards, the finding text, and the cited code.

The finding claims the HTML home response omits `Vary: Accept`. I'll read the negotiation code and the tests that cover it.

The rewrite sets `Vary` only on the markdown path. I'll check whether the HTML response gets that header anywhere else, and whether `/` is cacheable.

RR-authz-11 Uphold

Trigger (produced). `TwinPaths` maps only `/` to `/index.md`. `TryRewriteToTwin` (`markdown-content-negotiation-server.cs:89-117`) handles GET and HEAD. When `PrefersMarkdown` is false it returns at line 105, before the `OnStarting` callback that calls `AppendVaryAccept` (lines 109-114). That is the HTML path: no `Accept`, `text/html`, a browser list, or `*/*`. The tests already produce it: `RootWithAcceptHtml_Should_NotServeMarkdownBody` (line 98), `BrowserLikeAccept_Should_NotServeMarkdownBody` (line 222), and `GetAsync("/")` in `WebMcpDiscovery_Should_BeReadableWithoutJavaScript` (line 201). None of them assert `Vary`.

`Vary: Accept` is added only after a rewrite. `RootWithAcceptMarkdown_Should_ReturnMarkdownTwin` asserts that (line 95). `UseAgentSearchAdvertisement` then replaces `Vary` with `Host, X-Forwarded-Host, X-Forwarded-Proto` (`agent-search-advertisement-server.cs:71`) and its Design says the negotiation `OnStarting` still appends `Accept` only when `/` was rewritten. A search of `source/container-apps/web` finds no other `Vary` assignment on `/`. `UseAgentDiscoveryLinks` adds `Link` on both forms of `/` and does not set `Vary`. Response compression can add `Vary: Accept-Encoding`. That does not nominate `Accept`.

Impact. The Design (lines 18-19) says `Vary: Accept` is there so a shared cache stores the HTML and markdown variants separately. A stored response without `Vary` may be reused for a later request with a different `Accept`, so an HTML-first entry can be served to `Accept: text/markdown`. The markdown entry is not that case: it already names `Accept`. Nothing in this tree sets `Cache-Control` on `/`, and there is no response-cache or output-cache middleware. `BlazorSettings.Prerender` defaults to true, and the home route is the anonymous prerendered document. The response is a 200 a shared cache may store heuristically. No deployed `curl -I` was run. The header gap is in the code path the tests already hit.

Checked and left standing. Direct `GET /index.md` is always markdown and is not a `TwinPaths` key, so it does not need `Vary: Accept`. The published service worker matches navigation to `index.html`, which is not in `wwwroot`. It does not add `Vary` to the server HTML response. A signed-in prerender differs by session. That is a separate cache question. It does not put `Accept` on the anonymous HTML response.

Remedy. Register the existing `AppendVaryAccept` `OnStarting` for every GET or HEAD whose path is in `TwinPaths`, including when the HTML form is served. Keep the append. The advertisement middleware assigns `Vary` to the origin list before the body, and `OnStarting` still runs after that. Add `Vary` contains `Accept` to the browser `Accept` case already in `markdown-content-negotiation-tests.cs`.

ORACLE_RESULT: Done

Status: complete
