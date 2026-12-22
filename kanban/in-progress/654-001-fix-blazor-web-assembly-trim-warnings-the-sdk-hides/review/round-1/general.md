# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: cc3170ad48d998496b34f6a011eb71811e28ae8b..90045e8765731dfc62460d2131f30af6d27dfff6
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: source/container-apps/web/projects/web-spa/components/page-agent-context.cs:246

Opportunity. The (JsonNode?) casts are what keep JsonArray.Add off its generic reflection overload, but nothing in the source or build says so. Trigger: a later edit adds JsonArray.Add(someString) or drops a cast that looks redundant. Impact: the IL2026 warning returns, and an ordinary publish hides it because the Blazor SDK suppresses trim warnings. Fix: ban the generic JsonArray.Add overload for web-spa with a message that names the JsonNode cast. Recurrence: that banned-symbol entry. Wontfix rationale: the task Notes exclude turning WebAssembly trim warnings into errors while residuals remain, current behavior is correct, and a repository-wide ban would also hit foundation-server and timewarp-402 call sites outside this task.

## Reviewer notes

Reviewed the full product diff (16 source files), the serializer options it replaces, the callers, the existing tests, and the recorded Results.

JSON behavior: ContractSerializationDefaults adds only camelCase naming and a string enum converter, and neither affects string arrays or dictionaries of JsonElement. Draft arrays therefore stay compact with the same escaping, and stored baselines still compare equal. Discovery keeps web defaults and indentation, and its explicit property names carry over. AskTagCandidate is a positional record with no default values, so generated deserialization matches the reflection path. Relay arguments still read object values as JsonElement.

Annotations: InputSelectNumber<T> and Part.SampleType carry the preservation requirement through to InputSelect<T> and OpenComponent.

Policy: no pragma, SuppressMessage or NoWarn was added, and the seven ids stay off the root list. The new files have Purpose regions and no stray comments.

Task fit: all three checklist items are met. Identity sites are gone from the recount, every remaining repository call is named with a reason, and package members are listed by name. The residual rows sum to the recorded totals per id. The restatement matches the task.

Record: build, diagnostic publish and audit results are present. No test run is recorded; the related files are not standalone runfiles and were left to CI under the walk rules. Existing integration tests cover the discovery document fields and the draft arrays. One nit, M1, is recorded as wontfix.
