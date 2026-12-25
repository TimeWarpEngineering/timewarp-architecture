# RR-tests-09 by grok-4.7 (reviewer-grok)

I'll judge only RR-tests-09 against the review standard, the finding's evidence, and the cited code.

The finding claims empty tests, a repeated handler check, unused types, and unread AzureAd settings. I'll read those files in the master tree.

RR-tests-09 Uphold

The tautology, the mediator-only success checks, the empty types, and the unread `AzureAd` sections are all in the tree today. The remedy matches that code.

`Start_Without_Exception` (`web-test-server-application-tests.cs:34-37`) asserts `true.ShouldBeTrue()` after `SetupOnce` boots a host. Many other classes in `web-server-integration-tests` already fail in their own `SetupOnce` when that boot throws, including `js-initializer-import-graph-tests.cs`, `agent-readiness-tests.cs`, and `open-api-served-route-coverage-tests.cs`. Host-free classes such as `track-event-validator-tests.cs` do not boot a host, so "every other class" is wider than the project. That does not save this test: nothing filters on its `WebTestServerApplication` tag, and deleting the class removes only an extra boot.

`Ok_Given_SomeEvent` (`track-event-endpoint-tests.cs:38-45`) calls `WebTestServerApplication.Send`. `Send` is `ScopedSender.Send` (`test-server-application.cs:72-73`), so it never leaves the mediator. `Handle_Returns.Ok_Given_Valid_Request` (`track-event-handler-tests.cs:40-47`) is that same call and the same non-null check. `Handle_Emits` in that file calls `handler.Handle` and checks the log and the counter, so the file is not all duplicate. `ValidationError` (`track-event-endpoint-tests.cs:48-55`) does use HTTP, through `ConfirmEndpointValidationError` (`web-api-test-service.cs:29-36`), and only for an empty name. No test sends a valid `TrackEvent.Command` to `POST api/analytics/events` (`track-event-contracts.cs:26`). The OpenAPI test only reads the document (`open-api-one-of-tests.cs:92`). The endpoint Purpose says the endpoint returns success. The success method does not show that. Changing it to `GetResponse`, as `hello-tests.cs:93-95` already does for Hello, is the right fix. Leave `Handle_Emits`.

`hello-handler-tests.cs:38-42` sends `Name = "SomeEvent"` and only checks non-null. The co-located `Ok_Given_Valid_Request` (`hello-tests.cs:89-106`) is compiled by `web-jaribu-tests.csproj` (`features/**/*-tests.cs`), calls `GetResponse`, and requires `Message` to be `Hello, Bob!`. The calls differ. The handler Design (`hello-handler-application.cs:7-8`) says this handler has no problem-details path, and the HTTP test already requires the message the handler builds. Deleting the weaker host test loses no success outcome.

The failure text "The SignIn handler" is in `track-event-endpoint-tests.cs:63`, `track-event-handler-tests.cs:54`, and `hello-handler-tests.cs:49`. Correct the two analytics copies. Deleting the hello file removes the third.

`Constants` (`constants.cs:7`) is an empty `public static class` with no reference. The non-generic `TestServerApplication` (`test-server-application.cs:85-95`, `#if(api)`) has no constructor call. The API host in use is `ApiTestServerApplication` (`api-test-server-application.cs:11`).

Both cited test `appsettings.json` files (`:2-7`) hold `thefreezeteam.b2clogin.com`, client id `f61bdae5-1d7e-4bab-8a51-ccf0c28db536`, and `thefreezeteam.onmicrosoft.com`. No `.cs` file names `AzureAd`. Entra binds `Authentication:Entra` (`entra-authentication-options-application.cs:35`). `WebApplicationHost` does load a test project's `appsettings.json` (`web-application-host.cs:75-83`), and the other sections in the web-server test file are read (`WebAuthnOptions`, `AgentTokenOptions`, `SiteMetadata`). `AzureAd` is not. web-server's own section (`appsettings.json:28-34`) is the nil client id, `contoso.onmicrosoft.com`, and a comment that it is a legacy placeholder. Delete those three sections and leave the rest of each file. They ship with the default template (`web` defaults true; the unconditional excludes do not drop these files). A web-off generate excludes `tests/container-apps/web/**` and `source/container-apps/web/**`, so "every generated app" is the default, not every flag combination.

A smoke search for the bare string `thefreezeteam` also hits the nav link `https://thefreezeteam.com/` (`NavMenu.razor:205`) and the SPA tests that assert it. Search the `AzureAd` section, not the whole tree.

Trigger is produced: these tests run, and the settings ship in a default generated app. Impact holds: one extra host boot, a track-event HTTP success path that the endpoint test appears to cover, and the old tenant name in generated test settings. The listed deletions and the HTTP success call are the smallest fix.

ORACLE_RESULT: Done

Status: complete
