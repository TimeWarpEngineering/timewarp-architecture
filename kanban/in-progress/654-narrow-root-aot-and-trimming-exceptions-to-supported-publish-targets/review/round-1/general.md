# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 68a23ba1f4b5063cb09e3df05e6e29c3121bcf89..adf9d149fd48de6b2dfcc91db34b3882cb8650d3
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: Directory.Build.props:106

Violation. The trimmed WebAssembly evidence is vacuous, and the root comment and Results present it as proof. Trigger (produced): any Release publish of web-spa. The Blazor WebAssembly SDK sets SuppressTrimAnalysisWarnings=true by default (Microsoft.NET.Sdk.BlazorWebAssembly.Current.targets:19 in SDK 11.0.101), and Microsoft.NET.ILLink.targets then passes --notrimwarn to the trimmer and turns EnableTrimAnalyzer off. Targeted command, run to check whether the SDK hides these ids: `dotnet msbuild source/container-apps/web/projects/web-spa/web-spa.csproj -p:Configuration=Release -getProperty:SuppressTrimAnalysisWarnings -getProperty:PublishTrimmed -getProperty:EnableTrimAnalyzer` (plus a few related properties). It returned SuppressTrimAnalysisWarnings=true, PublishTrimmed=true, EnableTrimAnalyzer=false. Impact: web-spa is the only trimmed supported target that is not Native AOT, and it cannot report IL2026, IL2067, IL2070, IL2075 or IL2104 whatever its code does. Checklist item 2 (identify remaining causes and affected supported paths, fix actual issues) is ticked but was not done for it. The comment at lines 106-110 says the ids are not silenced and that this publish does not emit them, which tells a maintainer the app is trim-clean. Results also gives no exact publish commands, and its result line names only 'the host and dev CLI publishes', so the task's 'reproducible evidence' is missing. Fix: publish web-spa once in Release with -p:SuppressTrimAnalysisWarnings=false (add -p:TrimmerSingleWarn=false for per-member detail, and turn warnings-as-errors off for the diagnostic run). Record in Results the exact commands and the hits, split into this repo's code and packages. Fix real hits in this repo's code or file a follow-up task for them. Correct the comment and Results to say that the Blazor SDK suppresses trim analysis for the WebAssembly app. Keep the seven ids out of the root NoWarn; that removal is correct. Recurrence: the corrected comment names the SDK switch, so later silence is not read as proof.

### M2 — Severity: suggestion — Status: open

- Location: tests/tools/agent-identity-cli-tests/agent-identity-cli-tests.csproj:2

Opportunity. The only place IL2026 and IL3050 really fired has no check that catches their return. Trigger (produced): someone adds a reflection JsonSerializer call to tools/agent-identity-cli or AgentIdentityClient. agent.cs is not in timewarp-architecture.slnx, `dev build` compiles only the tools/dev-cli/dev.cs runfile, and no workflow names agent.cs. The test project that links the CLI services does not enable the trim or AOT analyzers, and no csproj, props or targets file sets IsAotCompatible, so timewarp-identity is unchecked too. Impact: the fix can regress with green CI and show up only at the next manual publish of agent.cs. The root comment's publish list also leaves out this CLI, the one Native AOT publish that needed code fixes. Fix: set EnableTrimAnalyzer and EnableAotAnalyzer to true in agent-identity-cli-tests.csproj for the linked services, and in timewarp-identity.csproj for the client (IsAotCompatible is the alternative there if it is clean). Or, in the template repository only, have `dev build` compile agent.cs in Release the way it compiles dev.cs. Add the agent-identity CLI to the comment's list. Recurrence: the SDK analyzers then fail the build, because warnings are errors here.

## Reviewer notes

Scope: product commit 1b5691be7 on top of 51261a76d, plus the kitchen record. The branch's wider diff against origin/master belongs to tasks that already landed, so it was not reviewed.

Suppression removal: all seven IL ids and their analyzer-exception lines are gone from Directory.Build.props, and the audit baseline drops the same seven entries. The remaining IL2026 and IL3050 entries are the Debug-only attributes on the Blazor program, still listed in the inventory. No replacement suppression was added. Every C# runfile other than agent.cs and dev.cs sets PublishAot=false, so the removal does not switch on new failures elsewhere.

JSON change: CliJsonContext keeps camelCase, case-insensitive reads and WhenWritingNull. PascalCaseEnumJsonConverter keeps string enum names and still rejects integers, and a test covers the numeric rejection. The named --json types print the same property names and order as the old anonymous types, and a new test pins that. AgentIdentityClient now uses typed JsonTypeInfo overloads, still sends {} for start requests, and all five wire types are registered. Turning LocalKeyStore, CliJson and AgentHttpClient into static classes removes needless service registrations, and every caller is updated.

Goal check: the restatement matches the task. Dev CLI MSB3030 and IDE0211 stay with task 655, and no platform was added.

Conclusion: the code is sound. The evidence is not complete, because the trimmed WebAssembly publish has trim warnings switched off by the SDK (M1). The agent CLI fix has no automated guard (M2).
