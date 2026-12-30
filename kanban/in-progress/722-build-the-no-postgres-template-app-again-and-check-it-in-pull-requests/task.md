# Build the no-Postgres template app again and check it in pull requests

## Description

An app generated with `--postgres false` from the published 2.0.0-beta.51 template does not build.
The release run pushed every package, then failed in `template-publish-smoke`:
https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/52740345791

```
web-server/directory-sync/directory-endpoints.cs(7,94): error CS0246: The type or namespace name
'IDirectoryOperations' could not be found
```

`source/container-apps/web/projects/web-server/global-usings.cs` has
`global using TimeWarp.Architecture.Features.Admin.DirectorySync.Application;` inside its
`#if(postgres)` block (line 65 at 4a5e147). Directory sync is part of every web app:
`DirectoryEndpoints` compiles and `program.cs` registers it with or without Postgres. The
monorepo always defines `postgres`, so its own build cannot see the mistake.

Pull requests generate and build `SmokeDefault` only. The no-Postgres app is built only by the
nightly matrix and by the smoke that runs after a release has already pushed its packages, so the
mistake reached nuget.org.

## Propagation

template-only

## Requirements

- An app generated with `--postgres false` builds with zero warnings and errors, and its own tests
  pass. Look for further errors behind this one: the compiler stopped at the first.
- In that app the directory sync page and its endpoints resolve their services at run time. The
  in-memory path in `directory-store.cs` is what they use there.
- Fix the cause where it is: usings that every app needs stand outside the `postgres` block. Do not
  exclude directory sync from the no-Postgres app and do not add a second using at the file.
- Every pull request and master push that runs `template-smoke` also generates and builds
  `SmokeNoPostgres`. A mistake like this one must fail the pull request, before a release.
- Keep the added time small. Template smoke takes about 11 minutes today, about as long as
  `ci (integration)`. Pack once and reuse the packages and the restored package folder. Measure the
  job before and after, and record both in `work.md`. When it becomes the slowest job by more than
  a few minutes, run the two builds side by side if the runner has the memory for it.
- The nightly matrix keeps every variant and its app tests.
- Update the comments that say pull requests run `SmokeDefault` alone (`workflow.yml`,
  `workflow-command.cs`, `template-smoke-matrix.cs`, and any guide that repeats it).

## Checklist

- [x] The failure is reproduced from the current master before the fix, with the command in `work.md`
- [x] `--postgres false` app builds and its tests pass
- [x] Directory sync services resolve in that app
- [x] Pull request template smoke covers `SmokeNoPostgres`; shown to fail when the using is put back
- [x] Job time before and after recorded
- [x] Comments and guides agree with what runs

## Out of scope

- Cutting a release. The fix ships with the next one.
- Adding the other flag-off variants to pull requests.
