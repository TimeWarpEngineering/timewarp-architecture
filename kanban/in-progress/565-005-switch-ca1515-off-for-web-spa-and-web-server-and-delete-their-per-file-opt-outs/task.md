# Switch CA1515 off for web-spa and web-server, and delete their per-file opt-outs

## Description

### Summary

Turn CA1515 off for the `web-spa` and `web-server` projects with one line each, and delete every per-file CA1515 section in `.editorconfig` that exists for those two projects.

### Why

Steven 2026-12-03, on the 96 per-file CA1515 sections tasks 565-002 and 565-003 left in `.editorconfig`: "just switch it off".

CA1515 ("consider making public types internal") flags every public type in an application project. It assumes no other assembly references an application. That is false for these two: web-server references web-spa, and the test projects reference both. So every type they share needs an exception, and 91 of the 96 sections are for these two projects. A rule that needs an exception per shared type is not earning its place there.

The rule stays on where its assumption holds: the test projects (no exceptions) and api-server, grpc-server, yarp and the dev CLI (five exceptions).

### What

- Add a project-level CA1515 opt-out to `web-spa.csproj` and `web-server.csproj`. Reason on each, one line: other assemblies reference this application (name them), so CA1515's premise does not apply.
- Delete every CA1515 section in `.editorconfig` that covers files compiled into web-spa or web-server, including the `**/*.razor.cs` section, the `features/**/*state*.cs` sections, and the sections for `source/container-apps/web/features/**` files. Keep the sections for `source/container-apps/api/projects/api-server/program.cs`, `source/container-apps/yarp/program.cs`, `source/container-apps/yarp/trusted-proxy-forwarded-headers.cs`, `tests/common/timewarp-testing/in-proc-test-ports.cs`, and `[source/container-apps/**/*-tests.cs]` (that one is CA1852, not CA1515; leave it).
- Before deleting a section, check it does not also cover a file compiled into a project where CA1515 is still on (api-server, grpc-server, yarp, dev-cli, a test project). If it does, keep a section for that file alone.
- Do not make any type public again. The types tasks 565-002 and 565-003 made internal stay internal.
- Remove or correct Design-region text in web-spa and web-server source files that says a file is opted out of CA1515.
- Update `.timewarp/suppression-baseline.json` the way the repo's tooling expects when suppressions move.

## Goal (implementer restatement)

CA1515 assumes nothing else references an application. That is false for these two. web-server, web-spa-integration-tests, and web-spa-playwright-tests reference web-spa. timewarp-testing, web-server-integration-tests, web-spa-integration-tests, and web-spa-playwright-tests reference web-server. A separate editorconfig exception for every public type those callers share is the wrong shape.

Each project gets one CA1515 opt-out, and the reason on that line names those referencing assemblies. The 92 `.editorconfig` CA1515 sections whose globs match only files under `source/container-apps/web/` come out. Every one of those globs was expanded against the tree: no match sits outside that tree, and none is a `*-tests.cs` file or a file compiled into api-server, grpc-server, yarp, the dev CLI, or a test project, so no leftover single-file section is required. Four CA1515 sections stay: api-server `program.cs`, yarp `program.cs`, yarp `trusted-proxy-forwarded-headers.cs`, and `in-proc-test-ports.cs`. The `[source/container-apps/**/*-tests.cs]` section is CA1852 and stays.

Types that tasks 565-002 and 565-003 made internal stay internal. No web-spa or web-server source file says it is opted out of CA1515, so no Design region needs a correction. `.timewarp/suppression-baseline.json` records the two new project opt-outs and the editorconfig CA1515 count moving from 96 to 4, which is how the ratchet matches a suppression that moved.

Acceptance: both projects carry that one-line opt-out; `.editorconfig` has no CA1515 section for a web-spa or web-server file; making one type public in a project where the rule stays on fails the build, and that edit is reverted; the committed diff changes no type visibility; the baseline matches the tree; `./bin/dev build` finishes with 0 warnings and `./bin/dev template-smoke` passes.

## Checklist

- [x] `web-spa.csproj` and `web-server.csproj` each carry one CA1515 opt-out with the reason
- [x] `.editorconfig` has no CA1515 section for a web-spa or web-server file
- [x] CA1515 still reports in api-server, grpc-server, yarp, the dev CLI and the test projects (prove it on one: make a type public, see the build fail, revert)
- [x] No type changed visibility
- [x] `.timewarp/suppression-baseline.json` matches
- [x] `dev build` 0 warnings; `dev template-smoke` passes

## Results

CA1515 is off for web-spa and web-server, because other assemblies reference those applications. web-server, web-spa-integration-tests, and web-spa-playwright-tests reference web-spa. timewarp-testing, web-server-integration-tests, web-spa-integration-tests, and web-spa-playwright-tests reference web-server. The 92 per-file `.editorconfig` sections for files those two projects compile are gone. Four CA1515 sections remain: api-server `program.cs`, yarp `program.cs`, yarp `trusted-proxy-forwarded-headers.cs`, and `in-proc-test-ports.cs`. The co-located `[source/container-apps/**/*-tests.cs]` section stays on CA1852. No type changed visibility. `.timewarp/suppression-baseline.json` records the move: `.editorconfig` CA1515 is 4, and each project file records one CA1515 opt-out.

### How to validate

- Smoke: `./bin/dev build`. Expect: exit 0, 0 warnings. Result: succeeded in 107.6s.
- Smoke: `dotnet build source/container-apps/grpc/projects/grpc-server/grpc-server.csproj` with `Program` public, then revert. Expect: the build fails on CA1515. Result: `program.cs(16,29): error CA1515`, Build FAILED. The file was reverted and matches HEAD. No Jaribu runfile was added or edited, and no test names CA1515, so none was run. CI runs the suite.
- Smoke: `./bin/dev template-smoke`. Expect: the default variant passes. Result: `Template smoke SUCCEEDED`, exit 0, 494s.
- Smoke: `ganda repo audit`. Expect: exit 0. Result: 43 passed, 0 failed, 1 warning (`vscode-window-icon`, the existing advisory). `analyzer-suppressions` passed: 796 suppressions, none above the baseline.

### Review disposition

- Rounds: 1. Effort 2, roster: general (review oracle).
- Final counts: bug 0, suggestion 0, nit 0 (0 open, 0 fixed, 0 wontfix).
- Disposition: `clean`. No findings. No wontfix and no escalation.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-03)
- Implementation: project opt-outs, 92 editorconfig sections removed, baseline updated, grpc-server CA1515 probe reverted (2026-12-03)
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-03T11:30:44Z
- Review oracle: round 1, general reviewer (claude, model claude-opus-5-5), effort 2, turn cap 120, session not reported; disposition clean, 0 findings — 2026-12-03
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 35effa31-a426-4841-8c63-f3ecc9295bb8, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-03T11:32:07Z

## Review

- Round 1: Done
