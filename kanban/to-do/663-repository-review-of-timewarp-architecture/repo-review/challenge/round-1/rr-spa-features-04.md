# RR-spa-features-04 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-features-04 against the review standard, the finding's evidence, and the cited code.

The finding says an agent save leaves the open profile form stale and the next Save overwrites it. I'll read the form, the update action, and the settings pages that claim to merge.

RR-spa-features-04 Uphold

The open profile form keeps the copy it took at load. `CopyCommandFromProfile` runs only from `OnInitializedAsync`, `HandleCancel`, and `HandleValidSubmit` (`ProfilePage.razor:83`, `:150`, `:153`). It is not called when `ProfileState` changes, and this page has no `ShouldReRender` reconcile.

`UpdateProfile` is an agent action on this page (`ProfilePage.razor.cs:21`, `ActionVisibility.Agent`). The dispatcher binds the tool arguments and runs `ActionCatalogEntry.Execute` (`web-mcp-dispatcher.cs:253`). That is a new command, not the form's `Command`. `HandleSuccess` replaces `ProfileResponse` (`profile-state.update-profile.cs:59`). `FormPrefillScope` only applies a `FormSuggestion` draft (`FormPrefillScope.razor:158`); a save does not go through it. The inputs stay bound to `Details` (`Command`).

The next Save sends that command (`ProfilePage.razor:149`). The server writes every field from it (`update-profile-handler-application.cs:57-69`; operation text is "Replace the current user's profile settings."). There is no version check. A successful Save of another field therefore stores the old display name again, and nothing tells the person the agent's value was replaced.

Checked and not a counterexample: Prefill writes the form and does not save, so it is a different tool. Cancel calls `CopyCommandFromProfile` and would pick up the new snapshot; the trigger is Save, not Cancel. The avatar name reads `ProfileResponse` and can show the new name while the input still shows the old one. A failed Save does not write the old values back; it hits the copy-after-failure path in RR-spa-features-03. The Authentication and AI pages replace a clean command from `ShouldReRender` (`AuthenticationPage.razor:283`, `AiPage.razor:269`). That is the same remedy this trigger needs: the form is still clean when the agent saves, so replacing it then keeps the new display name when another field is edited afterward. They do not merge field by field into an already dirty form; that stronger case is outside this trigger.

Status: complete
