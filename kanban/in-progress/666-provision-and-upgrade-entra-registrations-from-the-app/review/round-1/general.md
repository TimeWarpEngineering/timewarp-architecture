# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 5751a9b56e27c9659be6515a5d223d147801d5df..d003576a73f629fdae9127e07693b63a9393c372
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-server/entra-provisioning-endpoints.cs:68

Violation. The granted-scope check compares the token response scope with the bare name (Application.Read.All or Application.ReadWrite.All), while line 49 requests the fully qualified https://graph.microsoft.com/ form. Trigger (produced): any live discover or confirm. The Microsoft identity platform auth-code-flow page documents that a request for https://graph.microsoft.com/mail.read returns scope https://graph.microsoft.com/mail.read; the bare form is documented for bare requests. Impact: the check fails with Missing delegated grant, the callback returns 403, and neither plan nor apply can run. This is from the documented contract, not a live call. Fix: normalize each returned scope by stripping the https://graph.microsoft.com/ prefix and compare case-insensitively, so both forms are accepted. Recurrence: a handler test with a stub token endpoint that returns the qualified form and the bare form (see M4).

### M2 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-server/entra-provisioning-endpoints.cs:68

Violation. A read session is rejected when the returned scopes also contain Application.ReadWrite.All. Both schemes use the same provisioning client, and Microsoft documents (consent-types-developer) that an access token encodes every permission the application is granted for that resource, whatever was requested. Trigger (produced): the tenant administrator approves the write permission, as the guide asks, or the first confirm is consented; then run discover again. Impact: rediscovery fails with 403, yet rediscovery is the documented recovery step for every interrupted, denied or stale apply, so the flow cannot resume. Today M1 hides this; fixing M1 exposes it. Fix: require only that the requested scope, or for read the write scope that includes it, is present, and drop the rejection. The read grant already carries a null revision and ReconcileAsync then issues only GETs, so the server still enforces read-only behavior. Correct the guide's description of a separate read-only session to say the token may carry more. Recurrence: a handler test where the read token response lists both scopes.

### M3 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-server/entra-provisioning.cs:222

Violation. PasswordPending is saved before addPassword and cleared only on success, so a definite refusal is treated like a lost response. Trigger (produced): Graph answers addPassword with 403 because of a tenant credential policy or missing rights, or with 404 because the application created moments earlier has not replicated. Impact: no password was issued, but every later plan says Reconcile lost password before resuming, and apply throws until a tenant administrator inspects credentials, an operator sets EntraProvisioning:ReconciledOperation, and the server restarts. That contradicts the guide's recovery text (correct access and rediscover) and the task's policy-denial requirement. The request also uses the browser's cancellation token, so closing the tab during the call loses a secret that was really issued. Fix: when addPassword returns a definite 4xx status, clear PasswordPending, save a retryable stage, then rethrow. Keep it pending only for no response, timeout, 5xx or an unreadable success body. Check cancellation before the pending save, then send addPassword and store the result with CancellationToken.None. Recurrence: tests with 403 and 404 on addPassword that then succeed on a plain retry, and a cancellation during the call; the current denial test only denies the first GET of an upgrade.

### M4 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-server/entra-provisioning-endpoints.cs:109

Violation. Required coverage is missing: no test touches the endpoint file, and a search of tests for its callback paths or Graph scope names finds nothing. The recorded Results cover only ReconcileAsync called directly with a fake handler and do not say the authorization layer is untested. Trigger: any regression in that layer, with M1 and M2 as current examples. Impact: the security boundary the task asks to prove (SettingsWrite requirement, antiforgery, session-bound single-use grants, read grant unable to apply, plan and revision match, home tenant check, scope check, ordinary sign-in scopes unchanged) is unverified. Fix: add integration tests that run Register and Map on a TestServer with a stub OIDC backchannel, following entra-oidc-handler-round-trip-tests.cs. Cover a caller without SettingsWrite, a missing antiforgery token, a grant replayed or used from another session, plan versus apply grant mismatch, a stale revision, a wrong tid, and both scope response shapes, and that nothing is mapped when Enabled is false. ReconcileAsync needs an injectable HttpClient or handler at the endpoint to reach plan and apply. Record the runs in Results. Recurrence: those tests.

### M5 — Severity: suggestion — Status: open

- Location: documentation/developer/guides/entra-provisioning.md:36

Opportunity. The only operator instructions for this feature are in documentation/, which .template.config/template.json line 77 excludes from generated apps, while the endpoints and settings do ship. Trigger (produced): a generated app, which is what task 669 will use for live creation. Impact: its operator gets the EntraProvisioning keys, callbacks, approval path and password recovery procedure with no documentation, and tw-deploy's parameter notes mention neither EntraProvisioning nor RegistrationHomeTenantId. AGENTS.md says a live rule belongs in the skill that owns it. Fix: move the enablement, protocol and recovery content to a reference file under skills/tw-deploy/references/, link it from SKILL.md, and leave at most a pointer in documentation/. Recurrence: the skill lint and template smoke then cover the shipped copy.

### M6 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-server/entra-provisioning.cs:64

Opportunity. The baseline digest includes the deployment-owned target ClientSecret. Trigger (produced): after an in-place upgrade, the operator rotates that secret, which must happen before it expires. Impact: startup reports Deployment settings changed, activation is skipped, the authority falls back to the original single tenant, and partner sign-in fails. ReconcileAsync also refuses while in conflict, and the guide forbids deleting state, so the only way forward is to leave managed provisioning. The secret does not identify the registration, and activation already reads the current OriginalEntraAuthenticationOptions.ClientSecret. Fix: leave ClientSecret out of the baseline and keep home, authority, client ID, origin, instance and callback in it; adjust the upgrade test so a rotated secret stays Active with the new value and a changed client ID or authority still conflicts. If blocking on rotation is intended, state the reason in the Design region and document how to re-accept a baseline. Recurrence: that test.

### M7 — Severity: nit — Status: open

- Location: source/container-apps/web/features/settings/authentication-wiring-application.cs:8

Opportunity. Design regions still say the home tenant is only a GUID Authentication:Entra:TenantId, which RegistrationHomeTenantId makes untrue. Trigger: reading authentication-wiring-application.cs lines 8 to 9, get-site-settings-contracts.cs lines 14 to 15, or the AuthenticationPage.razor design text at lines 24 to 28, which also says organizations and common give no home tenant. Impact: Design regions are intent evidence, so the next editor gets a wrong rule. Fix: say the home comes from a GUID TenantId or from RegistrationHomeTenantId when the authority is organizations or common, in all three places. Recurrence: point the three regions at EntraAuthenticationOptions.HomeTenantId instead of restating the rule.

### M8 — Severity: nit — Status: open

- Location: source/container-apps/web/projects/web-server/entra-provisioning.cs:168

Opportunity. Every audience other than the two organizational values yields Unknown audience, check Graph read access. Trigger (produced): an existing registration whose audience is AzureADandPersonalMicrosoftAccount or PersonalMicrosoftAccount, both valid Graph values that were read back successfully. Impact: the plan calls a known audience unknown and sends the administrator to check permissions that are fine; the task asks for an actionable reason. Writes are still correctly blocked. Fix: keep the Unknown text for a missing or unrecognized value, and return a separate Unsupported audience action for the two personal-account values that says the registration must be changed to an organizational audience. Block writes with an explicit flag rather than the StartsWith test on line 183. Recurrence: a small enum for the plan action, with a test for each audience value.

## Reviewer notes

Reviewed the whole branch diff against the merge base: the reconciliation service, the endpoint and OIDC registration, options and validator changes, program wiring, tests, the guide, and the recorded Results. Checked the call sites that read HomeTenantId, the existing Entra scheme registration, the existing OIDC round-trip test, the template exclusions and the tw-deploy skill. Compared the authorization code with public Microsoft Learn pages on token responses and consent.

The reconciliation logic holds: the exclusive lock spans read, compare and write, the journal is authenticated and replaced atomically, the confirmation digest covers the full application JSON, creation is keyed on uniqueName, an upgrade patches only signInAudience, and activation keeps the original home with organizations. Unknown audiences cannot authorize a write. Single-tenant installs are unchanged when provisioning is disabled.

The weak part is the delegated authorization layer. Its scope check does not match the documented response format (M1), it refuses read tokens once write access is consented (M2), and it has no tests (M4). Password issuance confuses a refusal with a lost response (M3). The remaining findings cover documentation that does not reach generated apps (M5), secret rotation breaking activation (M6), stale Design text (M7) and a misleading audience message (M8).

The implementer restatement matches the task, so there is no misread. No targeted command, build, test or audit was run.
