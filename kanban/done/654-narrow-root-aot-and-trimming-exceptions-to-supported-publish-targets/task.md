# Narrow root AOT and trimming exceptions to supported publish targets

## Description

Root Directory.Build.props suppresses seven app-wide IL diagnostics with a rationale that AOT support was deferred. Determine which are still needed on currently supported publish targets.

## Propagation

likely

## Checklist

- [x] Identify the documented supported target and mode combinations, then exercise the standard publish entry points in representative configurations.
- [x] For IL2026, IL2067, IL2070, IL2075, IL3050, IL2104 and IL3053, identify remaining causes and supported affected paths. Fix actual issues before scoping any residual exception.
- [x] Retire unused root exceptions and justify any remaining target-specific allowances with reproducible evidence. Reconcile the audit baseline and verify publish and generated smoke.

## Session

- Created: 01a29d80-08d3-7292-b175-c43a4f8573ff (2026-12-22)

## Notes

Keep the separate file-based dev CLI MSB3030 and IDE0211 workarounds in their own task. This task does not add a new supported platform.
