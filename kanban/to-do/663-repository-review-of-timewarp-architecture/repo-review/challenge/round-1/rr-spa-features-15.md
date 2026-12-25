# RR-spa-features-15 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-features-15 against the review standard, the finding's evidence, and the cited code.

The finding claims a repeated profile fetch and a second page load. I'll read those call sites in the master tree.

RR-spa-features-15 Revise

The repeated profile request is real on a signed-in shell navigation, and the settings pages can start a second load, but only while the snapshot is still missing. The written trigger ("any page change") and the impact ("a late response can replace newer state") do not match the code.

`MainLayout.razor:11` renders only `@Body`, and each shell page owns its own `TimeWarpPage`. `TimeWarpPage.razor:440` mounts `Profile` in that frame. `Profile.razor:69-78` calls `FetchProfileData` from `OnInitializedAsync` when the circuit is interactive and `CheckAuthorization` passes. A null policy means signed in (`base-component.auth.cs:28-30`). `Routes.razor:50-51` keeps `AuthenticationStateListener` beside the router, so it survives navigation and requests the profile only when the principal is authenticated (`AuthenticationStateListener.razor:70-72`). Opening the Profile route requests it again (`ProfilePage.razor:74-81`). `FetchProfileData` always builds a `GetProfile` query and assigns `ProfileResponse` (`profile-state.fetch-profile-data.cs:38-44`). Nothing short-circuits a snapshot that is already stored.

`ComponentBase.RunInitAndSetParametersAsync` in Microsoft.AspNetCore.Components 11.0.1 calls `StateHasChanged` before it awaits an incomplete `OnInitializedAsync`. `BaseComponent` does not override that method, and `ComponentBase.OnInitializedAsync` returns a completed task, so the first real await is the page's own fetch. The first render and `OnAfterRenderAsync(firstRender: true)` can run while that fetch is still in flight.

- `AiPage.razor:191-206` always calls `LoadAsync(refreshSiteSettings: true)` on an interactive init, then calls it again when the chat-target or site-settings snapshot is missing.
- `AuthenticationPage.razor:260-279` and `SetupPage.razor:25-41` fetch in `OnInitializedAsync`, then fetch again only when `!SiteSettingsState.HasSnapshot`.

`ApiHandler` uses one semaphore per store and state type for `GetRequest` through the network call, and `HandleSuccess` runs on that same continuation after the release (`api-handler.cs:5-10`, `57-96`). A second `FetchProfileData` or `FetchSiteSettings` waits, then sends. It does not apply an older response after `UpdateProfile` (`profile-state.update-profile.cs:55-68`). `ClearProfileData` does not take the semaphore (`profile-state.clear-profile-data.cs:25-28`), so a fetch that is already in flight can write the profile back after sign-out.

Counterexample for the trigger: a signed-out shell page returns at `Profile.razor:75` and does not fetch. Login, Logout, and Choose Microsoft 365 render `TimeWarpFocusedPage` (`LoginPage.razor:75`, `LogoutPage.razor:11`, `ChooseMicrosoft365Page.razor:30`) and do not mount `Profile`. Counterexample for "load twice": once `HasSnapshot` is set, the `OnAfterRender` path on those three pages does not dispatch. A later visit is one refresh from `OnInitializedAsync`. The AI page's Design at `AiPage.razor:19-20` states that this init refresh is deliberate even when sign-in already loaded site settings.

Corrected claim: Opportunity. While signed in, every `TimeWarpPage` route mounts a new `Profile` and requests the profile again; the listener also requests it when the session is authenticated, and the Profile page requests it once more. On the first interactive render of AI, Authentication, or Setup, before that page's snapshot is stored, `OnAfterRender` starts a second load while the init load is still in flight. Trigger: produced — a signed-in move from one `TimeWarpPage` route to another, and the first open of those three settings pages with no snapshot yet. Impact: another profile round trip on each such move, and a second settings or chat-target round trip on that cold open. The calls are serialized per state, so a later update on that state is applied after the in-flight fetch; a fetch already in flight can still restore the profile after `ClearProfileData`. The byte or latency cost is unmeasured. Fix: leave the profile load with the listener, delete the shell and Profile-page fetches, and copy the snapshot into the Profile form when it arrives (`CopyCommandFromProfile` currently runs only after the page's own fetch, `ProfilePage.razor:135-144`). On the three settings pages, skip the after-render load while the init load is active. Recurrence: a browser test that counts profile requests across two signed-in shell navigations, and a test that the settings fallback does not dispatch while the init action is active.

ORACLE_RESULT: Done

Status: complete
