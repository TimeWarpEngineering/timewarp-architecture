# RR-spa-features-17 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-features-17 against the review rubric, the finding's evidence, and the cited code.

The finding claims three pieces of SPA code are dead and should be deleted. I'll check those claims against the master tree.

RR-spa-features-17 Revise

The three leftovers are real, and the stated impact is not. Nothing in a generated app presents a finished page that does nothing. The weather sample page loads forecasts. The to-do routes are an unlabeled skeleton and are not navigation destinations.

**Corrected claim.** Opportunity. Delete `FetchCurrentUserActionSet`, the uncalled `WeatherForecastModule`, and the to-do SPA pages. Leave the weather page.

Trigger (produced). `FetchCurrentUserActionSet` and `features/to-do/` ship with `web`, whose template default is true. `WeatherForecastModule` ships only when `api` is on (also the default). `.template.config/template.json` excludes `source/container-apps/web/projects/web-spa/features/weather-forecast/**` under `(!api)`, so that module is not in every generated app.

Evidence. A search of `*.cs` and `*.razor` finds `FetchCurrentUserActionSet` only in `authorization-state.fetch-current-user.cs`. `AuthorizationState.Roles` and `Permissions` are written only in that handler. SPA policies use session claims: `identity-session-authentication-state-provider.cs` copies `GetCurrentSession.Response.Permissions` onto the principal, and `policy-registration.cs` registers `RequireClaim`. Sign-out calls `AuthorizationState.Initialize` (`profile-state.sign-out.cs:104`). `AuthenticationStateListener.razor:79` calls `ClearCurrentUser`. `sign-out-state-tests.cs:86` sets `RolesList` by reflection. The product `using static GetCurrentUser` is only the unused action. `authorization-state.cs` Design still says mock demos fetch through `GetCurrentUser`.

`WeatherForecastModule.ConfigureServices` discards both arguments and is not `IModule`. `program.cs:257` calls `SuperheroModule.ConfigureServices` under `#if grpc` and never calls `WeatherForecastModule`. `WeatherForecastsPage` is `[Page("/WeatherForecasts", Navigable = true)]` with `[Nav(NavGroup.Demos, Order = 2)]`, and `OnInitializedAsync` dispatches `FetchWeatherForecasts` into the table.

`TodoItemsPage` is `[Page("/todoitems")]` and `TodoItemPage` is `[Page("/todoitems/{TodoItemId:Guid}")]`, both without `Navigable`. The page generator defaults that flag to false, and `PageRegistry` lists only navigable pages. `page-registry-tests.cs` expects `TodoItemPage` absent and does not expect `TodoItemsPage`. `TodoItemList.razor` renders the text `Todo Item List`. `TodoItemForm.razor` is an `EditForm` with no fields, and its comment calls it a skeleton. The Save button in `TodoItemFormContainer.razor:17` has no click handler. `TodoState` is an empty class whose Design says the components call the API.

Impact. A generated web app carries an action and a role cache that no policy reads, an uncalled registration type when `api` is on, and two developer routes that render a caption and an empty form. The weather demo still loads.

Fix. Delete `FetchCurrentUserActionSet` and the `GetCurrentUser` contract, and correct the `AuthorizationState` Design. Keep `ClearCurrentUser`. Delete `WeatherForecastModule` only. Delete `features/to-do/` in the same change as the to-do contracts (RR-slices-12), and drop the `Features.ToDo` import. `FormContainer`'s only Razor caller is `TodoItemFormContainer`; `FormActions` has other callers, so delete `FormContainer` with the pages. `page-attribute.md` uses `TodoItemPage` as the generator example, so that page is documentation drift once the type is gone.

ORACLE_RESULT: Done

Status: complete
