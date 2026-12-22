# Remove the incompatible AutoFixture FakeItEasy adapter and retire NU1608

## Description

The published template references AutoFixture.AutoFakeItEasy 4.18.1 with FakeItEasy 9.0.1. The adapter declares FakeItEasy below 9.0. The generated build surfaced NU1608 when the test-wide exception was absent.

## Propagation

required

## Checklist

- [x] Check the two affected web integration projects and remove the unused adapter and central pin. Preserve FakeItEasy where its own API is used.
- [x] Remove the test-wide NU1608 exception and reconcile the audit baseline downward.
- [x] Verify package restore, the affected integration tests, and the default generated app smoke without NU1608.

## Session

- Created: 01a29d80-08d3-7292-b175-c43a4f8573ff (2026-12-22)

## Notes

Use the released template and the original integration projects as the regression inputs.
