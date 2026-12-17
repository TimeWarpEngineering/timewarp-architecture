# Playwright tests read the bound brand, not the template's

## Description

Three Playwright suites hard-code the template's brand, so every instance that follows `tw-brand`
fails them without touching any shell code:

- `first-paint-playwright-tests.cs`: `#55409c`, `timewarp-horizontal.svg`, a 48px logo, a purple
  Fluent ramp.
- `narrow-shell-playwright-tests.cs`: the desktop logo file name.
- `breadcrumb-playwright-tests.cs`: the link colour of the secondary role.

`tw-brand` says brand is configuration only. These tests make it a code change in every instance.

## Requirements

- Each expected colour, logo source and logo size comes from the `BrandOptions` the app under test
  is bound to (or from values derived from it the way the shell derives them), not from literals.
- The suites pass unchanged in an instance whose only brand change is `BrandOptions` in web-server
  `appsettings.json`.
- A test proves that: it runs the suites against a non-template `BrandOptions`.

## Checklist

- [x] List every brand literal in the Playwright and other UI tests.
- [x] Replace each with a read of the bound brand.
- [x] Add the non-template brand run.
- [x] Say in `tw-brand` that no test edits are needed after a brand change.

## Propagation

required

## Session

- Created: 10f52d17-9de4-4734-8cdd-39d4e45081e1 (2026-12-16), filed from a crunchit session
- 2026-12-17: PR #831 now targets master (the set's `fix/crunchit-regen` base had no CI trigger). It conflicts with master in `tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs`, because task 624 (PR #829) changed the same file. Merge origin/master, keep 624's key binding and this task's bound-brand reads, re-run the gates, and push.

## Notes

- Found while regenerating crunchit from `v2.0.0-beta.41` with
  `--web true --postgres true --yarp true --api false --grpc false` (crunchit task 060). The
  instance carries a hand fix for this; when this lands, the instance takes the template version.
