# Fix the nightly template test and make its failures impossible to miss

## Description

The nightly template test generates an app for every flag combination and runs that app's own tests. It has failed 29 nights in a row, and nobody noticed. Pull requests smoke only the default variant and do not run the generated app's tests, so these failures reach master unseen. Find the cause of each failing group, fix it, and make sure Steven hears about the next failed nightly.

## Propagation

likely

## Evidence

- Last success: run 45464359953, 2026-11-24, at `ae1180d4e`. First failure of the streak: run 45670214300, 2026-11-25, at `2e90c2460`. Latest failure read: run 51608433964, 2026-12-24, at `a262ed549`.
- The table comes from the logs of eight of the 29 failed runs. The causes marked "likely" are leads, not proof.

| Failing test in the latest run | Variants | Since | Lead |
|---|---|---|---|
| `WebMcp_Sections_Should_Cite_Only_Published_Tools_And_Routes` | NoPostgres | first failure | Likely `cd159e785` (feedback became Postgres-only, `.template.config/template.json:159-168`). The shipped `wwwroot/llms.txt:198` still names `/Feedback`, a page that app does not have. The app looks wrong. |
| `Home_Page_Context_Carries_Title_Purpose_Tools_And_Headings` | NoPostgres | first failure | Same change. The test expects the feedback page's description. |
| `SubmitFeedback_Should_Require_Only_Members_Whose_Omission_Fails` | NoPostgres | second sampled run | The test was added by `2b94bc7b5` and reads `/api/feedback`, which is not in that app. |
| `Dual_Route_Should_List_Session_And_Bearer_As_Alternatives` | NoPostgres | second sampled run | The test was added by `c52a9447e` and reads the feedback attachment route, which is not in that app. |
| `Checkbox_Label_Should_Align_Beside_Box_And_Toggle_On_Click` | NoPostgres | run 47370465305 | The test opens `/Feedback`. |
| `CtrlK_Should_ShowAsk_And_TheKeyState`, waiting for `AskThumbsUp` | NoPostgres | first failure, up to run 50074517203 | Likely the same feedback change. The latest run stops earlier in the test, so this may come back once the next row is fixed. |
| `CtrlK_Should_ShowAsk_And_TheKeyState`, waiting for `AgentAskNotConfigured` | all seven that failed | between 50074517203 and 51608433964 | Likely `5926d50c6` (PR 842). `AgentAsk.razor` now shows that text only to someone who can set up AI, and `AgentAskNotAvailable` to others. |
| `ChooseFiles_Should_OpenThePicker_And_SpaceTheActions` | varies: none to five per sampled run, two in the latest | first failure | Intermittent. The file picker does not open within 10 seconds. |
| `Upload_prompt_and_reset_update_the_page_and_the_shell` | WebOnly | also seen in run 49038106935 | Intermittent. An element is missing when the test measures it. |

Seen in earlier runs and gone from the latest: `Typed_Id_Should_Be_String_Uuid_With_Description`, `Description_Attribute_Should_Reach_The_Document`, `Agent_Skill_Digests_Should_Match_The_Serve…`, `FirstPaint_Should_MatchTheSettledShell`, `PageContext_Should_Redact_Fingerprint_Key_Suffix_And_Email`, `Desktop_1280px_Should_Keep_Full_Sidebar_An…`, `Button_Shows_Denied_Streams_A_Preview_And_…`. The names ending in … are cut short.

## Requirements

- For each failing group, find the first bad commit or the cause, and decide whether the generated app or the test is wrong. Record both here before fixing.
- Do not skip, loosen or delete a test to get to green unless the test itself is shown to be wrong, with the reason recorded. A test of a feature that a variant does not contain may be left out of that variant, in the same way the feature is.
- The two intermittent tests need a cause as well. A longer timeout or a retry alone is not a fix.
- For each test that has since recovered, record whether a commit fixed it or it may be intermittent.
- A failed nightly must reach Steven. Recommended route: the workflow opens one GitHub issue assigned to Steven, updates that same issue on each further failure, and closes it on the next green nightly. The issue names the variants, the failing tests and the run. This needs no ganda change.
- A nightly that is cancelled or times out also counts as failed.
- The issue step runs only for the scheduled run on master. It has its own job with the smallest permission it needs, and the test job stays read-only.
- If the issue route turns out not to work, for example because it does not notify Steven, propose the alternative instead of building it when it needs a ganda change. A marker in `ganda reposet show live` is one.
- Nothing of this alert ships in generated apps.

## Checklist

- [x] Record the cause and the app-or-test decision for each group in the table.
- [x] Fix each group. For `llms.txt`, a variant without a page must not advertise it.
- [x] Add the alert, and test its open, update and close decisions without filing real issues.
- [ ] Prove the fixes with a full matrix run on the branch, not only the pull request checks: `gh workflow run workflow.yml --ref <branch> -f mode=nightly`. Record the run link. Every variant passes with its app tests.
- [x] Run each intermittent test repeatedly in a generated app, and record the counts before and after.
- [x] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

- The matrix run lasts between three and four hours. Run the affected variants locally first, and wait for the hosted run in the background.
- Overlaps. None of these blocks this task:
  - 685 makes database tests fail when Docker is missing. Those tests also run in the generated apps, so a nightly can fail for that reason later. Leave the skip handling to 685.
  - 688 changes which pull requests run the smoke. It does not run the variants or the app tests on them. Leave the path lists to 688.
  - 689 moves the smoke app away from this repository's tool manifest and may change where the smoke generates its apps. Leave that move to 689.
- If a cheap check on pull requests would have caught the NoPostgres group, describe it here with its running time. Do not add it without Steven's agreement, because it makes every pull request slower.

## Session

- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)
