# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3fcbab98f89a03838d104ff2ed956b4fe1352433..af1daf44d9c59e8f1d6fd4819fe3e1cbfb0b6df8
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-server/entra-provisioning-endpoints.cs:178

Violation. The guide dead-ends the documented lost-password recovery. Trigger (produced): the addPassword response is lost, so the journal stays at PasswordPending. The operator removes the orphan credential, sets EntraProvisioning:ReconciledOperation, restarts and rediscovers, as skills/tw-deploy/references/entra-provisioning.md says. EntraProvisioning.ReconcileAsync still returns Action "Reconcile lost password before resuming" whenever PasswordPending is true, without reading ReconciledOperation (entra-provisioning.cs, `if (supported && journal.PasswordPending)`). The guide renders the approve button, and accepts confirm or apply, only for Create, Upgrade or Verify. The administrator therefore sees only Discover registration, forever. The JSON protocol still completes this recovery, and Lost_Password_Requires_Operator_Reconciliation exercises it at the service level. Impact: the checklist's safe resume or recovery fails in the browser flow, and the page never names the ReconciledOperation setting. Fix: decide in ReconcileAsync whether the plan can be applied. Return the reconcile action only while ReconciledOperation differs from the operation or the orphan credential is still listed; otherwise return the normal action. Name the setting in the Issuing password text. Recurrence: replace the three string checks on Plan.Action (this gate and two in entra-provisioning-guide.cs) with one typed member on Plan, such as a closed enum or CanApply, and add a guide test that recovers a lost password through to Restart required.

### M2 — Severity: bug — Status: open

- Location: kanban/in-progress/667-guide-entra-provisioning-in-browser-setup-and-authentication-admin/evidence/readme.md:1

Violation. The recorded screenshot does not show the change. Trigger (produced): open evidence/admin-setup.png. It shows only the Setup title and breadcrumb: no guide button, no checklist, no "Nothing is waiting." evidence/readme.md says to look at the Microsoft 365 setup action above the checklist, and work.md How to validate links it as the Setup entry point. evidence/admin-authentication.png shows the button, but the policy form had not loaded (empty sections, App registration tenant not set), so it does not show the shared guide above the policy editor. Impact: the Setup entry point has no visual evidence, and the button's placement against real content cannot be judged on either page. Fix: retake both after the content is ready. On Setup wait for data-qa=OpenEntraGuide and the checklist or its empty state; on Authentication wait for an enabled data-qa=AuthenticationSave. The Playwright test already takes admin-setup.png and authentication-page.png after those waits, so its output can be used. If the pages stay empty after waiting, the settings fetch is failing in that environment and that needs explaining in work.md. Recurrence: take evidence from the Playwright screenshots that wait on content.

### M3 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-server/entra-provisioning-endpoints.cs:106

Violation. Every remote sign-in failure in guide mode redirects to guide=denied, which says "Tenant consent missing or declined. Ask the home tenant administrator to review delegated permissions". Trigger (produced): the provisioning client secret expires or is wrong. work.md records the current one expiring on 2026-12-31. The code exchange then fails, OnRemoteFailure fires, and the page blames consent. A lost correlation cookie or a sign-in left past the 10-minute limit can get the same message. Impact: the checklist asks for distinct, actionable states, but the administrator is sent to the wrong person for the wrong fix. Fix: in OnRemoteFailure inspect the failure. Send access_denied, consent errors and the "Missing delegated grant" failure to denied. Send everything else to a separate step that says authorization did not complete, and to check the provisioning client credential and callbacks with the deployment owner, then start discovery again. Do not print the raw error. Recurrence: guide protocol tests for one consent denial and one failed token exchange, each asserting its own message.

### M4 — Severity: suggestion — Status: open

- Location: skills/tw-deploy/references/entra-provisioning.md:86

Opportunity, documentation drift. The deployment reference ships in generated apps and does not mention the browser guide. Its Browser protocol section still tells the operator to submit raw form POSTs with a token to /admin/entra-provisioning, and the key table says Enabled is what registers the endpoints. Trigger (produced): an operator or agent follows this reference after the change. The route is now always mapped, and ?guide=start serves a status page even when provisioning is disabled. Impact: the reader takes the manual path and misses the supported one, including the Restricted requirement and the saved-policy version check that apply only in the guide. Fix: say that Admin Setup and Admin Authentication open the guide, that Restricted tenants must be saved first, and that a policy change expires the plan. Keep the form protocol as the scripted alternative, and correct the Enabled row. Update the Design region of entra-provisioning-endpoints.cs with the guide mode and policy version check too. Recurrence: none by tooling; this is prose owned by tw-deploy.

### M5 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor:55

Opportunity. The Setup action is inside the SiteSettingsResponse condition and inside the section labelled Setup checklist, while Authentication renders the same component unconditionally. Trigger (produced): the settings fetch is slow or fails. Setup then shows no way into the guide, as in admin-setup.png, although the guide loads its own settings on the server. The shared helper text "Save any tenant changes before opening the guide." also appears on Setup, where there is nothing to save. Impact: the setup entry point disappears when it may be most needed, and its copy refers to controls on another page. Fix: render EntraProvisioningLink above the condition and outside the checklist section. Show the save reminder only on Authentication, for example by moving that sentence into AuthenticationPage.razor or using a parameter. Give the block spacing there so the reminder and the App registration tenant line do not run together, as they do in admin-authentication.png. Recurrence: the retaken screenshots from M2.

### M6 — Severity: suggestion — Status: open

- Location: tests/container-apps/web/web-server-integration-tests/features/identity/entra-provisioning-tests.cs:435

Opportunity. The guide's own new safety logic is untested. The guide branch of RunProtocolAsync covers Graph 403, failed readback, retry, create and upgrade, then returns before the existing denied-callback cases. No test changes the saved tenant policy between preview and approval or apply, uses Any tenant mode, follows a failed callback to guide=denied, or cancels. Trigger (produced): a later edit drops the `current` check or the previewPlan check and every test still passes. Impact: the promise that approval cannot apply against a changed tenant policy has no regression guard. Fix: add guide cases that (1) save a policy change after preview and assert confirm and apply return the expired message with zero Graph writes, (2) use Any mode and assert the Save Restricted mode guidance with no challenge, (3) assert the denied redirect, and (4) cancel and assert the old revision is refused. Recurrence: these tests.

### M7 — Severity: nit — Status: open

- Location: source/container-apps/web/projects/web-server/entra-provisioning-guide.cs:18

Opportunity. The configuration source is shown as a .NET class name. evidence/admin-entra-provisioning.png reads "Active client: Not wired (EnvironmentVariablesConfigurationProvider)". After activation the managed source reads MemoryConfigurationProvider, and base settings, environment settings and user secrets all read JsonConfigurationProvider. Trigger (produced): any administrator opens the guide. Impact: the page does not tell the reader where to change the value, although the task asks for an understandable configuration source. Fix: map providers to plain labels, such as Environment variables, Command line, Managed provisioning, and the file name for JSON providers, with a neutral fallback. Recurrence: assert one label in the guide test.

## Reviewer notes

Reviewed the whole diff: the endpoint changes, the new guide renderer, the shared link component, both pages, both test files and the kitchen record. Also read the EntraProvisioning reconciler, the site settings store, the tw-deploy reference and task 677 on origin/master.

Correctness: traced discover, plan, confirm, apply and cancel through both callbacks. Session binding, the SettingsWrite check, antiforgery, one-use grants and revision matching are kept, and guide mode adds a policy version check. Dynamic values are HTML-encoded or parsed as GUIDs, and neither the page nor the failure text exposes credentials. The two-step button after each callback fits the Strict handle cookie. Lost-password recovery cannot finish in the guide (M1), and every remote failure is reported as a consent problem (M3).

Product pages: the guide page has a matching title, clear status and useful next steps, apart from raw provider class names (M7). The Setup screenshot is blank below its title, and the Authentication screenshot was taken before its form loaded (M2). Setup hides the action when settings are absent and carries copy that belongs to Authentication (M5).

Tests, documentation and record: creation, upgrade, Graph 403, failed readback and retry are covered through the guide. The new policy gate, denied callback and cancel are not (M6). The shipped reference has not caught up with the guide (M4). The recorded build, targeted tests, generated-app run and audit cover the change and were not rerun.

Scope: the implementer restatement matches the task. The final checklist item matches the accepted live evidence, and task 677 holds the remaining live checks. Conclusion: a fix pass is needed.
