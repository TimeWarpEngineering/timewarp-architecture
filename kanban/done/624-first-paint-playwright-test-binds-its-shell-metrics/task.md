# First-paint Playwright test binds its shell metrics

## Description

`tests/.../web-spa-playwright-tests/first-paint-playwright-tests.cs` measures the shell in the
page and reads the result into a `ShellMetrics` record. The script returns the keys `appBar`,
`logo`, `search` and `searchInput`. The record's properties are `AppBarBox`, `LogoBox`,
`SearchBox` and `SearchInputBox`. The keys never bind, the boxes are null, and the box assertions
throw `NullReferenceException` once the test gets past its colour check.

In the template the test may stop or pass before it reaches those assertions; confirm which, since
a test that cannot reach its assertions proves nothing.

## Requirements

- The script's keys and the record's properties match, and the box assertions run and pass.
- The test fails with an assertion message, not a null reference, when a box is missing.

## Checklist

- [x] Run the test in the template and record whether the box assertions execute today.
- [x] Make the keys and properties agree.
- [x] Assert the boxes are present before reading them.

## Propagation

likely

## Session

- Created: 10f52d17-9de4-4734-8cdd-39d4e45081e1 (2026-12-16), filed from a crunchit session

## Notes

- Found while regenerating crunchit from `v2.0.0-beta.41` with
  `--web true --postgres true --yarp true --api false --grpc false` (crunchit task 060). The
  instance carries a hand fix for this; when this lands, the instance takes the template version.
