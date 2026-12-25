# RR-tests-05 by grok-4.7 (reviewer-grok)

I'll judge only RR-tests-05 against the review standard, the finding's evidence, and the cited code.

The finding claims 61 web tests start the Api server without using it. I'll check the factory and those call sites in the master tree.

The factory still boots both hosts when `api` is on. I'll count the callers and see whether any of them actually talk to the Api server.

RR-tests-05 Uphold

The count and the unused boot both hold on master. `CreateWebWithApiAsync` (`tests/common/timewarp-testing/host-graph-factory.cs:71-92`) constructs an `ApiTestServerApplication` and a `WebTestServerApplication`. Exactly 61 files call it: 49 under `tests/container-apps/web/web-server-integration-tests/` and 12 co-located under `source/container-apps/web/`. The only other executable caller is `tests/common/timewarp-testing-tests/host-graph-factory-tests.cs`, which does use the Api host (a real `ApiServerApiService` round trip). `session-host-fixture.cs` only mentions the method in a comment.

None of the 61 files names `ApiTestServerApplication`. Their traffic goes through `WebTestServerApplication` (for example `agent-identity-client-round-trip-tests.cs` sets `HttpClient.BaseAddress` from the web host). Web.Server registers a named `api-server` client (`web-server-http-clients.cs:41`) and the test host points `Services:api-server` at the Api URL (`web-test-server-application.cs:18-24`), but nothing in these tests, and no web-server request path, calls that client. Weather forecasts, the one Web-to-Api call, live on Api and are exercised by the factory test, not by these files. Health checks map the web server’s own endpoint (`program.cs:357-366`) and do not dial Api during startup.

The trigger is produced for the default topology. Each call site is `#if(api)` `CreateWebWithApiAsync` / `#else` `CreateWebAsync`. This repo defines `api` (see `hello-tests.cs:8`), and the factory Design region (`host-graph-factory.cs:29-40`) says the api-on branch still boots both to preserve the old “boot everything” topology. The `#else` branch is the flag-off matrix, not a counterexample to the default run. Two of the 61 are fixtures (`principals-authorization-fixture.cs`, `protected-page-deep-link-fixture.cs`); four test classes start the Api through them, and `roles-endpoint-tests.cs` and `submit-tip-lightning-tests.cs` each boot it from more than one class. That increases the number of classes past 61. It does not shrink the file count or show a caller that needs the Api process.

Impact matches the code: an extra Kestrel listener and port preflight per class (`EnsurePortIsFree` on the Api port), plus the same conditional copied into all 61 files. The Design region still talks about 19 classes, while the call set has grown, which is the copy pattern. Calling the lost time a hypothesis is right. The recorded intent is preservation, not a rule that these tests must observe the Api. `hello-tests.cs` already says Hello never touches the Api and must run web-only.

The remedy is the smallest deletion. `CreateWebAsync` (`host-graph-factory.cs:57-67`) is under `#if(web)` and is already the flag-off path, so replacing the conditional with that call keeps both template symbols compiling. Leave `CreateWebWithApiAsync` for `host-graph-factory-tests.cs`, the one caller that asserts on `ApiTestServerApplication`.

ORACLE_RESULT: Done

Status: complete
