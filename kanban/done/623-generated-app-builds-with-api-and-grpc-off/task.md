# Generated app builds with api and grpc off

## Description

A generated app with `--yarp true --api false --grpc false` does not build. In
`source/container-apps/aspire/projects/aspire-app-host/ingress-resource.cs`, `ConfigureRoutes`
takes the `appHostProjects` parameter and uses it only inside `#if api` and `#if grpc`. With both
flags off the parameter is unused and the build fails on RCS1163.

## Requirements

- `dev build` passes in an app generated with yarp on and api and grpc both off, with no
  suppression added.
- A generation test builds that flag combination, so the next flag-only use is caught in the
  template's CI and not in an instance.

## Checklist

- [x] Reproduce: generate with the flags above and build.
- [x] Fix `ConfigureRoutes` (drop the parameter under that combination, or use it).
- [x] Check the other AppHost files for the same pattern under each single-flag-off combination.
- [x] Add the flag combination to the template smoke or generation tests.

## Propagation

required

## Session

- Created: 10f52d17-9de4-4734-8cdd-39d4e45081e1 (2026-12-16), filed from a crunchit session

## Notes

- Found while regenerating crunchit from `v2.0.0-beta.41` with
  `--web true --postgres true --yarp true --api false --grpc false` (crunchit task 060). The
  instance carries a hand fix for this; when this lands, the instance takes the template version.
