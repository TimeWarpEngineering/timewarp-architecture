# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: adf9d149fd48de6b2dfcc91db34b3882cb8650d3..9add447676c294fa6af1739ab438f70cb3c52289
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: Directory.Build.props:106

Violation, fixed. The trimmed WebAssembly publish was presented as proof of no trim issues although the Blazor SDK turns trim warnings off. The root comment now names SuppressTrimAnalysisWarnings and says silence is not evidence. Results records the diagnostic publish command and the counts. Child task 654-001 holds the remaining web-spa and package hits, by file. Targeted command, run to check the recorded counts: `python3 -I /tmp/task-654-classify-trim.py`, which reads the raw publish log. It returned the recorded totals: 57 from Roslyn, 67 from ILLink on repo paths, 240 from ILLink with no repo path. The seven ids stay out of the root NoWarn.

### M2 — Severity: suggestion — Status: fixed

- Location: tests/tools/agent-identity-cli-tests/agent-identity-cli-tests.csproj:10

Opportunity, fixed. Nothing caught the return of IL2026 or IL3050 in the agent CLI code. EnableTrimAnalyzer and EnableAotAnalyzer are now true in this test project, which compiles the linked CLI services, and in timewarp-identity.csproj. Targeted command, run to check that the switches take effect: `dotnet msbuild <project> -getProperty:EnableTrimAnalyzer -getProperty:EnableAotAnalyzer -getProperty:NoWarn -getProperty:TreatWarningsAsErrors` on both projects. Both switches and TreatWarningsAsErrors are true, and no IL id is in NoWarn. Microsoft.NET.ILLink.Tasks, which carries the analyzer, is in both restore graphs. The root comment now lists the agent-identity CLI publish.

### M3 — Severity: bug — Status: open

- Location: kanban/in-progress/654-narrow-root-aot-and-trimming-exceptions-to-supported-publish-targets/work.md:27

Violation. The record no longer shows that the supported publishes are clean, which the task checklist requires ('reproducible evidence', 'verify publish and generated smoke'). Trigger (produced): fix commit f521e9a8f deleted three entries from How to validate: `./bin/dev publish compose`, `./bin/dev template-smoke`, and the Release publishes of web-server, api-server, grpc-server, yarp, dev.cs and agent.cs. Nothing replaced them. Results still names the Aspire, dev CLI Native AOT and agent-identity CLI Native AOT publishes as supported, but gives no command or result for any of them and no longer says the seven ids are absent there. The only publish left in the record is the web-spa diagnostic run. The agent.cs publish is also out of date: its log is from 01:02, and this pass later changed timewarp-identity, which agent.cs compiles into its native image. The recorded web-spa counts were taken before the identity JSON change as well, and Results does not say so; only the child task hints at it. Impact: a reader of the finished task cannot tell why removing the seven ids is safe on the publishes that can report them. The one Native AOT publish that needed code fixes is unproven at this commit. Fix: (1) run `dotnet publish tools/agent-identity-cli/agent.cs -c Release` again and record the exact command, exit code and IL line count. (2) Restore the deleted Compose, template-smoke, server and dev CLI entries with their exact commands and results, and say they ran on commit 1b5691be7. They need no new run if the entry says why this pass does not affect them: the shipped template files changed only in a root comment, and dev.cs does not use timewarp-identity. For the web-server publish, which does use timewarp-identity, either run it again or say it is framework-dependent and not trimmed. (3) State in Results that the web-spa counts were taken before the identity JSON sites moved to source generation. Recurrence: a fix pass adds to How to validate and keeps earlier results that still apply, marked with the commit they ran on.

## Reviewer notes

Scope: the delta since round 1, which is product commit f521e9a8f plus the kitchen record up to 9add44767.

JSON change in timewarp-identity: the named WebAuthn creation and request options serialize the same property names in the same order as the old anonymous objects, including rp, user, authenticatorSelection, rpId and an empty allowCredentials array. ClientData keeps its JsonPropertyName values and stays case-sensitive. The AAGUID map keys are not renamed. The Entra tenant list keeps the Web defaults, so names stay camelCase, null domains are written, and reads ignore case. Stored rows therefore still parse. No reflection JsonSerializer call remains in the library or in tools/agent-identity-cli. The recorded test runs cover all of these call sites.

Analyzer guard: both switches evaluate to true in the two projects, warnings are errors, and the ILLink analyzer package is restored for both. agent-http-client.cs and the CLI endpoints are not linked into the test project. That is acceptable because the CliJson helpers they call accept only typed JSON metadata.

Trim evidence: the web-spa counts match the raw log, and the per-file list in 654-001 adds up to 67. The child task gives the command, the files, the package namespaces and a checklist, and it forbids putting the ids back at the root.

Goal check: the restatement matches the task. No platform was added, and the dev CLI MSB3030 and IDE0211 workarounds stay with task 655.

Conclusion: the product change is sound, and M1 and M2 are fixed. The record lost the publish and smoke results it had in round 1, and the agent CLI Native AOT publish was not repeated after its library changed (M3).
