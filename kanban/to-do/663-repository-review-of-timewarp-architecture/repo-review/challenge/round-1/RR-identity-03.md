# RR-identity-03 by grok-4.7 (reviewer-grok)

I'll judge only RR-identity-03 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The synthesis claim is a tab in the return URL bypassing both checks. I'll read those checks and every place that redirects with the value.

RR-identity-03 Uphold

Both checks let `/\t/evil.example` through, and both post-sign-in navigations hand that string to the browser, which removes the tab and treats the result as another host.

`LocalReturnUrl.Sanitize` (`source/container-apps/web/platform/identity-host/local-return-url-server.cs:23-41`) and `LoginPage.GetSafeReturnUrl` (`source/container-apps/web/projects/web-spa/features/identity/pages/login-page/LoginPage.razor:36-47`) share the same prefix test: empty or not starting with `/` falls back to `/`, and so do values starting with `//` or `/\`. A tab is none of those. The later path compare (`?`/`#` split, then the login, choose, or challenge path) does not match `/\t/evil.example`, so the original string is returned. The unit tests reject `//evil.example` and `/\evil.example` and do not include a control character (`tests/container-apps/web/web-spa-integration-tests/features/identity/login-return-url-tests.cs:35-43`).

The server Design region says this redirect cannot be pointed at an absolute URL (`local-return-url-server.cs:5-8`). The challenge endpoint stores the sanitized query value (`challenge-entra-endpoint-server.cs:127-132`). After the Microsoft 365 ticket, `EntraTicketHttp` sanitizes again and calls `Response.Redirect(returnUrl)` (`entra-ticket-http-server.cs:49-51` and `:106`). `Redirect` assigns the `Location` header with no further encoding. Kestrel’s field-value set allows HTAB and rejects the other C0 controls, so a tab is written and a newline is not. The URL Standard’s basic parser removes every ASCII tab or newline before parsing, so `/\t/evil.example` becomes `//evil.example`, a scheme-relative URL on another host. ASP.NET’s own `SharedUrlHelper.IsLocalUrl` rejects control characters in this same shape; these copies do not.

The SPA path does not depend on that header. Passkey sign-in and passkey account creation call `NavigateTo(..., forceLoad: true)` on the value `GetSafeReturnUrl` returned (`sign-in-state.sign-in-with-passkey.cs:72-74`, `sign-in-state.create-account-with-passkey.cs:79-82`). With a circuit or the WASM runtime already up (a passkey ceremony requires it), Blazor passes the original string to `navigateTo`. `forceLoad` takes the external branch and assigns `location.href` to that string, so the browser applies the same tab removal. The Microsoft 365 choose completion does this too, with `Destination` taken from the parked sanitized value (`sign-in-state.create-account-from-microsoft-365.cs:48`).

The trigger is constructed in the finding’s sense: nothing in the app emits a tab in `returnUrl`. A prepared link is enough, because `%09` is a normal percent-encoded query octet. Kestrel’s raw-query check does not reject it, and `Request.Query` / `SupplyParameterFromQuery` decode it to a tab before the check. A double-encoded `%2509` stays same-origin, and `//`, `/\`, and a non-slash prefix already fall back to `/`. Those are narrower cases, not a bypass of this one. YARP is not required for the SPA assignment, and the ingress routes do not rewrite `Location`.

The remedy matches the gap. One check should refuse control characters, as `SharedUrlHelper` does, and both copies should call it. The server still has to refuse the challenge path and `/Login/Microsoft365/Choose`, which the SPA check does not. A test per bypass form belongs on that function; the existing tests never pass a tab.

Status: complete
