# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: f521f322b456bede891701d739d460a21173e366..ee135a4e11348a17c1a6e65a927d3239d64cbe42
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings

No findings on this axis.

## Reviewer notes

Reviewed the delta since round 1 (8f9657e9f..ee135a4e1): spa-generated-mediator.cs, the post-pipeline notification behavior, assembly-info-copy-tests.cs, and the updated Results. Round 1 listed no findings, so none are carried. The goal restatement still matches the task, so there is no misread to record.

Routing: the CI log shows 'No service for type RouteStackLocationReconciler' on the navigation failures I opened. In State.Plus beta.28 the generated RouteState registration requires that service, and the app never called AddTimeWarpStateRouting. The fix puts the call in AddWebSpaGeneratedMediator, which program.cs and the SPA test hosts share. The package method uses TryAdd, so it does not conflict with the later generated registration. dev-tools-host does not reference State.Plus directly and is not affected by this wrapper.

Reset: in State beta.28, StateTransactionBehavior passes a token linked to the state's lifetime, and Store.Reset cancels it. Passing CancellationToken.None for ResetStore only lets the identity and footer-link observers load into the new store. I read all the PostPipelineNotification handlers. Only those two act on ResetStore, and the other actions keep their original token. The removed Design sentence said the class was public, but it is internal, so removing it corrects the region.

Test expectations: decompiling State.Plus beta.26 and beta.28 confirms ShortHash changed from the last six characters to the first seven, and CommitDate now parses with AssumeUniversal and AdjustToUniversal. The new expected text follows that package change and the exact-match assertion is unchanged, so the check is not weakened.

Record: the nine test files in Results contain all 13 failed CI tests, and 177 of 177 passed with a clean build and audit. The namespaces used are existing global usings. A full integration run and template smoke after the fix are not recorded and are left to CI. No gates were run by this review. Conclusion: no findings.
