# Round 1 — general
**Date:** 2026-12-04
**Scope reviewed:** `git diff 1714dfd86..HEAD` (122 files). Every removed comment in `tools/dev-cli/services`
(90 files) was checked against the HEAD Design region of its file and its siblings by a helper read pass;
the findings below were re-verified by reading the diff and the HEAD files.

## Summary

The configuration half is right. TWA0053 and TWA0054 are warnings on the root `[*.cs]`, and all eight
per-area sections are gone. `allowed_prefixes` stays. `AGENTS.md` Hard rules names both ids. The `.githooks`
runfiles set `RunAnalyzers=false`, so the root setting does not break them. Package content stays
exempt through `tools/Directory.Build.props`, whose Design note is still accurate. No code expression
changed: the only code lines touched lost a trailing comment. The recorded gates cover the change:
self-install, `dev build` 0 warnings, dev-cli-tests and agent-identity-cli-tests, `template-smoke --matrix`,
and the audit.

The strip did not fully follow the task's own handling rule: "a reason or a constraint moves into Design
and names the member". One added Design line is factually wrong, and a security constraint was dropped.
Several smaller reasons were dropped too. Each one explains why the code looks the way it does, and
without it a maintainer could undo that code.

Checked and fine: the yarp `global::Yarp` reason and the trusted-proxy constraints (moved, or already in Design); the
`_ = ex;` best-effort catches (reason moved to Design); `explorer.exe` exit 1 (covered by
`services/deploy-browser.cs` Design); template-publish-smoke budgets and the registration-index lag (already in
Design); `workflow-template-repository.cs` `--depth=1` only on shallow (already in Design); `test-command.cs` and
`build-command.cs` reasons (already in Design).

## Issues

### Issue 1 — Severity: bug
- File: tools/dev-cli/services/template-smoke/template-smoke-matrix.cs:20
- Description: The added Design line "DottedSmokeName has no separator, so the kebab name comes from
  appNameKebab." is false. `DottedSmokeName = "Contoso.Shop"` has a separator. Its kebab name is the
  `DottedSmokeKebabName` constant, and the dotted case exists to prove that `appNameKebab` turns a dotted name into
  a DNS-1123 kebab name. The sentence is a garbled merge of two removed comments. The removed matrix comment
  said "Task 288: generate-only — a dotted name must reach the AppHost deploy parameters as a DNS-1123 kebab
  name through appNameKebab". The removed runner comment, at `template-smoke-runner.cs:229`, said "matrix names
  carry no separators, so the kebab name is the lower-cased name". The runner's reason is now nowhere. It is the
  only justification for passing `name.ToLowerInvariant()` as the expected kebab name.
- Suggestion: In the matrix Design, say that the DottedSmokeName variant is generate-only and asserts that
  `appNameKebab` turns the dotted name into `DottedSmokeKebabName`. In `template-smoke-runner.cs` Design, say that
  matrix names have no separators, so the kebab name the loop asserts (`name.ToLowerInvariant()`) is the
  lower-cased name.
- Status: open

### Issue 2 — Severity: bug
- File: tools/dev-cli/services/deploy-runner.cs:220 (also tools/dev-cli/services/aspire-publish.cs, `PublishFilesAsync`)
- Description: A security constraint was deleted with the `///` and did not move to Design. On `PublishFilesAsync`
  the removed text was: "`environment` is copied onto the aspire process for values the AppHost reads while
  publishing (the passkey host). Do not put secrets in it; they belong on `aspire deploy` only." On
  `PublishEnvironment` it was: "The passkey host only: secret values stay on the deploy process and are not written
  into the publish directory." Neither Design region now says that the publish environment must carry no secret.
  `deploy-runner.cs` Design says the passkey host is not a secret, and that user-secret values are copied into the
  aspire process environment for deploy. It does not say they must stay out of the publish environment. A later
  change could add the Neon or Entra secret to `PublishEnvironment`, and nothing would flag that the secret is
  then written into the publish directory.
- Suggestion: Add a Design line in `deploy-runner.cs` that names `PublishEnvironment`: it carries only the passkey
  host, and secret values stay on the deploy process and are never written into the publish output. Add a matching line in
  `aspire-publish.cs` that names `PublishFilesAsync`'s environment parameter.
- Status: open

### Issue 3 — Severity: suggestion
- File: source/container-apps/yarp/program.cs:62
- Description: The removed comment said "Forwarded-headers middleware has to be registered before any Map* call.
  A Use after Map does not run for a matched request, so the health endpoints are mapped second." Design keeps
  only "UseTrustedProxyForwardedHeaders runs before MapReverseProxy". The reason `ConfigureMiddleware` comes before
  `MapDefaultEndpoints` is gone. Swapping those two lines would leave the health endpoints without the trusted
  forwarded headers.
- Suggestion: Extend the Task 305 Design sentence: `ConfigureMiddleware` runs before every Map call, including
  `MapDefaultEndpoints`, because a Use after Map does not run for a matched request.
- Status: open

### Issue 4 — Severity: suggestion
- File: tools/dev-cli/services/template-smoke/template-smoke-packaging.cs:67
- Description: `PurgeStaleSmokeCacheEntries` lost its reason, and Design does not mention the eviction. The fixed
  2.0.0-smoke version stops nuget.org from shadowing the local packs, but not earlier smoke runs. Once NuGet's
  global cache extracts that version, later restores reuse it, and a local smoke tests stale platform code. CI has
  cold caches. Without the reason, the purge looks like dead weight.
- Suggestion: Add a Design line that names `PurgeStaleSmokeCacheEntries` and gives that reason.
- Status: open

### Issue 5 — Severity: suggestion
- File: tools/dev-cli/services/aspire-run.cs:75
- Description: `ValidateLaunchProfile` lost "launchSettings.json profile names are matched case-sensitively by
  dotnet run / aspire run". That is why the check uses `StringComparer.Ordinal`. Design does not say it.
- Suggestion: Add a Design line that names `ValidateLaunchProfile` and the ordinal match.
- Status: open

### Issue 6 — Severity: suggestion
- File: tools/dev-cli/services/aspire-deploy-preflight.cs:290
- Description: `RegistryAnswersAsync` lost "any HTTP status (401 included) means something is listening". Design
  says only that the registry "answers". A later success-status check would refuse a registry that requires
  auth.
- Suggestion: Add a Design line that names `RegistryAnswersAsync`: any HTTP response, 401 included, counts as
  answering.
- Status: open

### Issue 7 — Severity: suggestion
- File: tools/dev-cli/services/deploy/aspire-deploy-cluster.cs:99
- Description: `CollectClusterProblems` lost its precedence rule. A missing kind cluster is reported instead of the
  unreachable API, because it is the root cause. Design says only that this file decides which refusals reach the
  report.
- Suggestion: State that precedence in Design and name `CollectClusterProblems`.
- Status: open

### Issue 8 — Severity: suggestion
- File: tools/dev-cli/services/template-smoke/template-smoke-test-tables.cs:38
- Description: `FamilyTestArtifacts` lost the reason tier 1 also checks that each path is present: a renamed path
  would make the flag-off absence check pass vacuously. Neither this Design nor the test-runs Design says it.
- Suggestion: Add that reason to the Task 528 Design sentence.
- Status: open

### Issue 9 — Severity: nit
- File: tools/dev-cli/services/deploy-pipeline.cs:45
- Description: `SmokeAttemptTimeout = 90s` lost "A Neon cold start can spend most of this inside the request".
  Design covers the overall smoke budget, not why a single attempt gets 90 seconds.
- Suggestion: One Design clause that names `SmokeAttemptTimeout`.
- Status: open
