# Fix the TimeWarp.402 reference in generated checkout runfiles

## Description

Generate an app from the published 2.0.0-beta.46 template with all default flags. Running either standalone checkout test file fails to resolve its TimeWarp.402 project directive. The [template excludes the library project](https://github.com/TimeWarpEngineering/timewarp-architecture/blob/v2.0.0-beta.46/.template.config/template.json#L69) from generated apps, but the [agentic checkout](https://github.com/TimeWarpEngineering/timewarp-architecture/blob/v2.0.0-beta.46/source/container-apps/web/features/agentic-checkout/agentic-checkout-tests.cs#L4) and [credit-pack checkout](https://github.com/TimeWarpEngineering/timewarp-architecture/blob/v2.0.0-beta.46/source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs#L4) runfiles still reference it.

## Propagation

required

## Checklist

- [ ] Keep both runfiles pointed at the local TimeWarp.402 project in the template repository. In generated apps, emit `#:package TimeWarp.402` so the standalone files use the app's central platform pin. Verify neither app runfile references the excluded project.
- [ ] Extend the generated-instance smoke from task 658 to run both files through `dev test` in the generated default app. Keep the existing smoke assertions and ensure either standalone failure fails the smoke.
- [ ] Verify the two runfiles in the template repository and generated app, and run the build, template smoke, and audit. Exercise the matrix if altering template flags or symbols.

## Session

- Created: 01a29d80-08d3-7292-b175-c43a4f8573ff (2026-12-23)

## Notes

Use the existing generated-app platform pin. Keep the checkout test behavior and template feature flags intact.
