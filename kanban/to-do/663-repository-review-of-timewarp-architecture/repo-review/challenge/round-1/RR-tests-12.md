# RR-tests-12 by grok-4.7 (reviewer-grok)

I'll judge RR-tests-12 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding claims two shared-test notes are stale. I'll read those notes and the code they describe.

The notes and the default bearer are in the source. Next I’ll check whether CI still needs the cert workaround and whether the server actually validates tokens.

RR-tests-12 Uphold

Both notes are stale on current master, the trigger is produced, and the remedy holds.

The certificate sentences are `test-server-application.cs:7` and `host-graph-factory-tests.cs:33`. Both say CI runners have no trusted ASP.NET development certificate, which is why those clients accept any certificate error on loopback. `setup-ci/action.yml:26-29` defaults `dev-certs` to false, and lines 127-133 run `dotnet dev-certs https --trust` and put `~/.aspnet/dev-certs/trust` on `SSL_CERT_DIR` only when the input is true. The jobs that run these tests set it: `.github/workflows/workflow.yml:204-206` (`ci-group`, fast and integration) and `:490-493` (template smoke). `agent-readiness-tests.cs:164` builds `new HttpClient()` with `BaseAddress` taken from the test host. That address is `https://localhost:{WebPort}` (`in-proc-test-ports.cs:91`). A plain `HttpClient` has no validation callback, so that call succeeds in those jobs only because the certificate is trusted there.

The token sentence is `test-api-service.cs:9-10`, and the default is line 24: `bearerToken = "dummy-token"`. Lines 27-31 write `Authorization: Bearer …` onto the `HttpClient` that was passed in. `WebTestServerApplication`, `ApiTestServerApplication`, and `YarpTestServerApplication` pass the host's shared client during construction, so every later call on that client sends the placeholder. `null` does not remove a header already set. The test host is `Web.Server.Program`. Its default scheme is the identity-session cookie (`web-server-authentication.cs:105` and `:156`). The agent-token handler validates a well-formed bearer and returns `Fail` when `IAgentTokenStore.Validate` rejects it (`agent-token-authentication-scheme-server.cs:123-136`). `agent-protected-endpoint-tests.cs:86-91` records that result: a garbage bearer is 401 with `Bearer error="invalid_token"`. The scheme runs only when the endpoint policy lists it (`authentication-scheme-names-contracts.cs:16-22`).

Trigger. Produced. The three comments and the default argument are in the tree, and host construction stamps the shared client on every in-process web, API, and YARP host. No current assertion was found that fails because of that header. Anonymous 401 checks use a new `HttpClient` (`roles-authorization-tests.cs:70`). `GET api/settings/assistant` is anonymous and expects 200 through the shared client (`site-settings-boot-pending-migrations-tests.cs:79-81`).

Counterexamples that do not remove it. The loopback callback can stay: `dev test` does not set `SSL_CERT_DIR`, so a local process can still need it. The fix is to correct the CI sentence. `host-graph-factory-tests.cs:159` expects `Bearer dummy-token` from `MockAccessTokenProvider` (`mock-access-token-provider.cs:29`) on a separate client. Changing `TestApiService`'s default does not change that assertion. Call sites that need anonymity already pass `bearerToken: null`. No call site passes a real token through `TestApiService`.

Impact and remedy. A reader can copy a certificate bypass the CI jobs no longer need, or treat a shared-client call as anonymous while it sends `Bearer dummy-token`. On an agent-scheme endpoint that is `Fail` (`invalid_token`) rather than no credential. Correct the three notes. Make the default bearer null so host construction stops stamping the shared client, and let a test that needs a token pass it. An explicit non-null token still writes the given client's default headers. That is the same mutation, and today no call site does it.

ORACLE_RESULT: Done

Status: complete
