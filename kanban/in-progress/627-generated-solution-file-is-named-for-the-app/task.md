# Generated solution file is named for the app

## Description

`dotnet new timewarp-architecture -n Crunchit` writes the solution as `timewarp-architecture.slnx`.
`sourceName` is `TimeWarp.Architecture`, so the kebab-case file name is not replaced. The generated
dev CLI builds the solution by that literal name, so renaming the file by hand breaks `dev build`.

## Requirements

- The generated solution file is named from the app name in kebab case (`crunchit.slnx` for
  `-n Crunchit`), using the `appNameKebab` symbol the template already derives.
- Every reference follows: the dev CLI, `aspire.config.json`, CI workflows, skills and docs.
- The template repo's own solution name does not change.
- `dev build` and `dev test` pass in a generated app.

## Checklist

- [x] Find every literal `timewarp-architecture.slnx` in the template tree.
- [x] Rename on generation and replace the references.
- [x] Generation test asserts the solution name and that `dev build` finds it.

## Propagation

likely

## Session

- Created: 10f52d17-9de4-4734-8cdd-39d4e45081e1 (2026-12-16), filed from a crunchit session

## Notes

- Found while regenerating crunchit from `v2.0.0-beta.41` with
  `--web true --postgres true --yarp true --api false --grpc false` (crunchit task 060). The
  instance carries a hand fix for this; when this lands, the instance takes the template version.
