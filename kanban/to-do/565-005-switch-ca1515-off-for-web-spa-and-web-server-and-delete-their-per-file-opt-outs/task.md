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

## Checklist

- [ ] `web-spa.csproj` and `web-server.csproj` each carry one CA1515 opt-out with the reason
- [ ] `.editorconfig` has no CA1515 section for a web-spa or web-server file
- [ ] CA1515 still reports in api-server, grpc-server, yarp, the dev CLI and the test projects (prove it on one: make a type public, see the build fail, revert)
- [ ] No type changed visibility
- [ ] `.timewarp/suppression-baseline.json` matches
- [ ] `dev build` 0 warnings; `dev template-smoke` passes

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-03)
