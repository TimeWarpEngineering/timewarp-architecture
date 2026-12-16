# The crunchit name guard stays out of generated apps

## Description

`design-system-page-contract-tests.cs` and its fixture
`design-system-page-contract-test-fixture.cs` assert that the string `crunchit` never appears in
the design system page or its sources. `SourceProductName()` supplies the name. The guard exists
to keep the crunchit mockup's name from leaking into the template.

The guard ships in generated apps. In an instance named Crunchit the product name and every
namespace contain the string, so the two assertions cannot pass. In any other instance they guard
nothing that instance cares about.

## Requirements

- The guard runs in the template repo and is not in generated output (template-only code, or
  excluded in `.template.config/template.json`).
- An app generated with `-n Crunchit` passes the design system page contract tests unchanged.

## Checklist

- [ ] Move or exclude the two assertions and the `SourceProductName` helper.
- [ ] Check for other template-only guards that name a specific product and ship in generated apps.
- [ ] Generation test with a name the guard would have rejected.

## Propagation

required

## Session

- Created: 10f52d17-9de4-4734-8cdd-39d4e45081e1 (2026-12-16), filed from a crunchit session

## Notes

- Found while regenerating crunchit from `v2.0.0-beta.41` with
  `--web true --postgres true --yarp true --api false --grpc false` (crunchit task 060). The
  instance carries a hand fix for this; when this lands, the instance takes the template version.
