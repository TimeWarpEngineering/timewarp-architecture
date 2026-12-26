## Goal (implementer restatement)

The nightly template test generates an app for every flag combination and runs that app's own tests. It has failed 29 nights in a row, and nobody noticed. Pull requests smoke only the default variant and do not run the generated app's tests, so these failures reach master unseen. Find the cause of each failing group, fix it, and make sure Steven hears about the next failed nightly.
- Last success: run 45464359953, 2026-11-24, at `ae1180d4e`. First failure of the streak: run 45670214300, 2026-11-25, at `2e90c2460`. Latest failure read: run 51608433964, 2026-12-24, at `a262ed549`.
- The table comes from the logs of eight of the 29 failed runs. The causes marked "likely" are leads, not proof.
| `WebMcp_Sections_Should_Cite_Only_Published_Tools_And_Routes` | NoPostgres | first failure | Likely `cd159e785` (feedback became Postgres-only, `.template.config/template.json:159-168`). The shipped `wwwroot/llms.txt:198` still names `/Feedback`, a page that app does not have. The app looks wrong. |
| `Home_Page_Context_Carries_Title_Purpose_Tools_And_Headings` | NoPostgres | first failure | Same change. The test expects the feedback page's description. |
| `SubmitFeedback_Should_Require_Only_Members_Whose_Omission_Fails` | NoPostgres | second sampled run | The test was added by `2b94bc7b5` and reads `/api/feedback`, which is not in that app. |
| `Dual_Route_Should_List_Session_And_Bearer_As_Alternatives` | NoPostgres | second sampled run | The test was added by `c52a9447e` and reads the feedback attachment route, which is not in that app. |
| `Checkbox_Label_Should_Align_Beside_Box_And_Toggle_On_Click` | NoPostgres | run 47370465305 | The test opens `/Feedback`. |
| `CtrlK_Should_ShowAsk_And_TheKeyState`, waiting for `AskThumbsUp` | NoPostgres | first failure, up to run 50074517203 | Likely the same feedback change. The latest run stops earlier in the test, so this may come back once the next row is fixed. |
| `CtrlK_Should_ShowAsk_And_TheKeyState`, waiting for `AgentAskNotConfigured` | all seven that failed | between 50074517203 and 51608433964 | Likely `5926d50c6` (PR 842). `AgentAsk.razor` now shows that text only to someone who can set up AI, and `AgentAskNotAvailable` to others. |
| `ChooseFiles_Should_OpenThePicker_And_SpaceTheActions` | varies: none to five per sampled run, two in the latest | first failure | Intermittent. The file picker does not open within 10 seconds. |
| `Upload_prompt_and_reset_update_the_page_and_the_shell` | WebOnly | also seen in run 49038106935 | Intermittent. An element is missing when the test measures it. |
- For each failing group, find the first bad commit or the cause, and decide whether the generated app or the test is wrong. Record both here before fixing.
- Do not skip, loosen or delete a test to get to green unless the test itself is shown to be wrong, with the reason recorded. A test of a feature that a variant does not contain may be left out of that variant, in the same way the feature is.
- The two intermittent tests need a cause as well. A longer timeout or a retry alone is not a fix.
- For each test that has since recovered, record whether a commit fixed it or it may be intermittent.
- A failed nightly must reach Steven. Recommended route: the workflow opens one GitHub issue assigned to Steven, updates that same issue on each further failure, and closes it on the next green nightly. The issue names the variants, the failing tests and the run. This needs no ganda change.
- A nightly that is cancelled or times out also counts as failed.
- The issue step runs only for the scheduled run on master. It has its own job with the smallest permission it needs, and the test job stays read-only.
- If the issue route turns out not to work, for example because it does not notify Steven, propose the alternative instead of building it when it needs a ganda change. A marker in `ganda reposet show live` is one.
- Nothing of this alert ships in generated apps.
- Record the cause and the app-or-test decision for each group in the table.
- Fix each group. For `llms.txt`, a variant without a page must not advertise it.
- Add the alert, and test its open, update and close decisions without filing real issues.
- Prove the fixes with a full matrix run on the branch, not only the pull request checks: `gh workflow run workflow.yml --ref <branch> -f mode=nightly`. Record the run link. Every variant passes with its app tests.
- Run each intermittent test repeatedly in a generated app, and record the counts before and after.
- `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.
- The matrix run lasts between three and four hours. Run the affected variants locally first, and wait for the hosted run in the background.
- Overlaps. None of these blocks this task:
- If a cheap check on pull requests would have caught the NoPostgres group, describe it here with its running time. Do not add it without Steven's agreement, because it makes every pull request slower.
- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)

## Session

2026-12-25 · Investigate the nightly failures and validate fixes on task 694.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-25T17:23:56Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session b55b6579-a335-4895-a89a-36a95ae19367, max-turns 120, artifacts verdict.json — 2026-12-25T17:28:53Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T01:30:15Z

## Diagnosis before fixes

Run [51608433964](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/51608433964) and the corresponding sources show these failures.

- WebMcp sections — app defect. cd159e785 excluded Feedback without Postgres. Both llms.txt and auth.md still advertise /Feedback. Use an always-present route as the example. The default Ask support link also points to the missing page, so leave the default blank there.
- Home page context — test defect. The trailing assertion requests the excluded Feedback page's description. Keep the home assertions everywhere.
- SubmitFeedback required members (2b94bc7b5) and dual authentication (c52a9447e) — test defects. Both read absent Feedback operations from OpenAPI. Generate these cases with their operations.
- Checkbox (24533f164) — test defect. Only the Feedback email copy control needs the optional page.
- CtrlK — test defect. AskAnswerBar.CanFileFeedback excludes thumbs without Postgres. Separately 5926d50c6 restricted setup instructions to settings writers. The mock principal has no such grant. Assert the member message and absence of setup instructions. Assistant-off covers the privileged case.
- ChooseFiles — test synchronization defect. Both timeouts reach line 98 in the keyboard loop. Playwright .NET queues the first FileChooser subscription asynchronously (ChannelOwner.UpdateSubscription). Each transient wait tears interception down before the next key. Subscribe before navigation and hold interception through the gestures, completing each chooser before proceeding.
- Upload prompt — test synchronization defect. At line 43 the requirements selector returns null after its text passed. ProfilePage.Section replaces the initial controls during FetchProfileData. Wait for the populated Member working copy before reading geometry.

### Earlier failures

- Typed_Id description was restored by 477f34d37 copying Description into the schema.
- Description_Attribute and Agent_Skill_Digests were fixed in 4800e4be6 by deriving schema keys from types, gating feedback and hashing the actual served bytes.
- FirstPaint was fixed by 513db9c17 and 961529129 (metric keys and generated branding).
- Desktop_1280 had a hard-coded logo corrected in 961529129. The readiness timeout in 48142994454 may recur independently.
- PageContext redaction may be intermittent. Run 49865571764 saw Member instead of Ada Redaction after save, before redaction checks. No verified fix.
- Button_Shows_Denied was removed with dictation in 4096172a6.

### Discovery test found during smoke

The first NoPostgres build exposed IDE2000 after conditional removal. Put separating whitespace inside each optional section. The rebuilt app then exposed WebMcpDiscovery_Should_BeReadableWithoutJavaScript, whose unconditional llms assertion requires the excluded page. Keep the positive check with Postgres, require absence in both documents without it, and retain the Feedback example in Postgres output. The generated OpenAPI and SPA checks still run independently.

### Validation notes

The generated SmokeDefault baseline passed three runs each of ChooseFiles and Upload_prompt, using the generated Release Playwright executable with --filter-method and a fresh host per run. The first setup attempt before db init failed on missing migrations and did not reach a gesture. Wait for smoke to finish and restore the generated solution's local packages after smoke cleans its cache. Neither hosted race reproduced locally before the fix. The picker diagnosis is inferred from the failing keyboard line and the unawaited first subscription in Playwright 1.65.1 and 1.66.1, not an observed trace of the lost event.

A possible PR check is to run the NoPostgres generation and the WebMCP citations case. In an already built app that case took 345 ms locally. It needs a second app build, which alone took 103 seconds here, excluding packaging and CLI checks. The same build would have caught [scheduled run 51801946209](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/51801946209) failing with CS0246 after task 678 registered ChatKeyMergeStep unconditionally while importing AgentChats only with Postgres. No extra PR job added.

The alert listens to completion of CI/CD so cancellation cannot cancel its reporter. It reads the scheduled master job log and updates one open github-actions[bot] issue assigned to StevenTCramer. GitHub confirmed assignment eligibility (204). A replay of job 159514351042 grouped all seven failed variants and their tests. No live issue was filed. The packed nupkg includes only the app workflow and shared setup action under .github.

## Results

The nightly template tests now check Feedback only where the feature ships and verify the member-facing Ask state. NoPostgres apps omit the dead support link and discovery citations. The picker test keeps Chromium interception active across gestures, and the avatar test waits for the loaded profile. The NoPostgres app now imports AgentChats for the in-memory account merge registration. A scheduled master failure, cancellation or timeout opens one issue assigned to Steven and posts a comment on every repeat. The report includes smoke checks without a variant name. The next green nightly closes it.

### How to validate

Smoke the generated apps with `./bin/dev template-smoke --matrix --app-tests` or dispatch workflow.yml in nightly mode on the task branch. Expect all eight variants to pass. Run `python3 .github/scripts/test-nightly-alert.py` to simulate open, update, cancelled, timed out, close and green-without-issue decisions without writing to GitHub.

- `./bin/dev check-version` passed, beta.47 ahead of beta.46.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test` with the following file arguments selected their project classes serially (no JARIBU_MULTI guard except the discovery runfile). After the whitespace correction the four affected files ran again, and the added discovery runfile ran separately.
- `tests/container-apps/web/web-server-integration-tests/open-api-operation-security-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/open-api-required-request-members-tests.cs` passed.
- `tests/container-apps/web/web-spa-integration-tests/features/application/catalog-agent-feedback-page-context-tests.cs` failed in isolation with InvalidProgramException in generated mediator code under coverage, including with tiered compilation off. All 64 passed directly without coverage. `./bin/dev test --no-build --project web-spa-integration-tests` passed all 785 including this class with coverage. The isolated runner failure remains unexplained.
- `tests/container-apps/web/web-spa-playwright-tests/ask-surface-playwright-tests.cs` passed.
- `tests/container-apps/web/web-spa-playwright-tests/checkbox-field-playwright-tests.cs` passed.
- `tests/container-apps/web/web-spa-playwright-tests/feedback-attachment-picker-playwright-tests.cs` passed.
- `tests/container-apps/web/web-spa-playwright-tests/profile-avatar-playwright-tests.cs` passed.
- `tests/container-apps/web/web-spa-integration-tests/features/application/navigation-destinations-tests.cs` passed.
- `./bin/dev test source/container-apps/web/platform/agent-discovery/markdown-content-negotiation-tests.cs` passed.
- `./bin/dev template-smoke --variant SmokeNoPostgres` passed. Generated Release tests filtered to CtrlK, Checkbox, Home_Page_Context and WebMcp_Sections passed 4/4.
- `python3 .github/scripts/test-nightly-alert.py` passed offline.
- `ganda repo audit --fix` passed 46 checks, 0 failures, 0 warnings.
- `./bin/dev template-smoke` passed. Generated SmokeDefault Playwright runs after the fix passed ChooseFiles 3/3 and Upload_prompt 3/3, matching 3/3 each before.
- [First hosted matrix](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/51779127590) on b6fffd38a passed all reported groups. Only SmokeDefault failed, in DarkLogo at line 166 awaiting interactivity on the protected brand page. The dark suite enables prerender, but the passkey fixture returns on the static app bar at /Settings. Granting Developer and navigating while Settings still initializes can race authentication. Wait for interactive Settings and the signed-in account before changing roles in both dark tests. This is a test synchronization hazard inferred from the timeout, not a confirmed browser trace.
- After the hosted finding, `./bin/dev build` passed with 0 warnings and errors, `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/dark-theme-playwright-tests.cs` passed the dark suite and `ganda repo audit --fix` passed 47 checks.
- `gh workflow run workflow.yml --ref task/694-fix-the-nightly-template-test-and-make-its -f mode=nightly` passed on 0012c8948 in [run 51801758633](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/51801758633). Job 160146367145 confirmed generated-app test projects included and all eight variants passed (SmokeDefault, SmokeNoPostgres, SmokeNoApi, SmokeNoWeb, SmokeNoGrpc, SmokeNoYarp, SmokeNoApiNoGrpc and SmokeWebOnly). This manual dispatch does not trigger the scheduled alert.

### Round 1 fixes

- M1. Assignment subscribes Steven to the incident. Each repeat updates the summary and posts a new comment containing the run, conclusion and available failures so GitHub can notify subscribers according to their notification settings. Delivery to a real inbox was not tested.
- M2. Integrated master f76ad31d5 and moved the AgentChats import alongside the shared application imports. See the PR check evidence above.
- M3. Filed [694-001](../../to-do/694-001-omit-the-feedback-link-from-default-ask-scope-instructions-without-postgres/task.md) for the variant-specific Ask default across relay and settings. The measured default lives in a package shared by both variants.
- M4. Report the reason after the dash when the failure has no Smoke name, including Contoso.Shop and template UserSecretsId checks.

- `./bin/dev build` passed with zero warnings and errors after integration.
- `python3 .github/scripts/test-nightly-alert.py` passed offline, including POST versus PATCH, repeat failure, cancellation, timeout and non-variant failures.
- `./bin/dev template-smoke --variant SmokeNoPostgres --app-tests` compiled and ran all eight projects. Seven passed. Only Catalog_Should_DeepLink_Filter_And_Reject_An_Unknown_Slug failed, waiting for the app bar after an unhandled error at /DesignSystem. The generated Release `web-spa-playwright-tests --filter-method Catalog_Should_DeepLink` passed 3/3 in isolation. Cause unresolved. No test change. The repository account-merge-tests.cs has no standalone JARIBU_MULTI guard and runs in CI.

- `ganda repo audit --fix` passed 47 checks with no warnings or failures.

- [Integrated matrix 51828884399](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/51828884399) on 0079650e8 compiled all variants. Only PageContext_Should_Redact_Fingerprint_Key_Suffix_And_Email failed in SmokeNoPostgres and SmokeNoGrpc. Both logs show credential facts but only "Passkeys" in the Settings summary with no buttons. This is a test readiness gap distinct from the prior profile save failure. The page can supply a heading before the credential row reaches the summary. Require its public Created text while rejecting the fingerprint on every sample, then assert redaction.

- After the Settings readiness fix, `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/page-context-redaction-playwright-tests.cs` passed the selected Playwright class.

- `ganda repo audit --fix` passed all 47 checks after the Settings fix.

- `gh workflow run workflow.yml --ref task/694-fix-the-nightly-template-test-and-make-its -f mode=nightly` passed on 06b88acdc in [run 51859692284](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/51859692284). Job 160331530434 passed all 59 generated project runs across eight variants. SmokeDefault 9/9, SmokeNoPostgres 8/8, SmokeNoApi 8/8, SmokeNoWeb 2/2, SmokeNoGrpc 9/9, SmokeNoYarp 8/8, SmokeNoApiNoGrpc 8/8 and SmokeWebOnly 7/7.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done

### Review disposition

accepted-exceptions after 2 rounds, 0 open. Final counts are bug 2 fixed, suggestion 1 fixed, nit 1 fixed and 1 wontfix. M5 records the single local Catalog_Should_DeepLink failure in a generated NoPostgres app (unhandled error at /DesignSystem, cause unknown). The final hosted matrix passed all eight variants on 06b88acdc, the test passed 3/3 in isolation, and the new alert reports a recurrence. See `review/round-2/` and `review/disposition.md`.
