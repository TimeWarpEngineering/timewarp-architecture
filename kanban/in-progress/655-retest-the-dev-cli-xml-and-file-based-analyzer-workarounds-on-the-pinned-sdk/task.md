# Retest the dev CLI XML and file-based analyzer workarounds on the pinned SDK

## Description

Task 364 disabled dev CLI XML documentation after .NET 11 RC2 AOT self-install failed copying dev.xml. The CLI also carries an IDE0211 exception for the top-level file-based entry point.

## Propagation

likely

## Checklist

- [ ] Reproduce or rule out the original dev.xml copy failure on the pinned SDK, one setting at a time, through the generated CLI's normal self-install path.
- [ ] Check whether IDE0211 still flags the supported top-level file entry point. Keep the file-based CLI invocation and AOT install working.
- [ ] Remove obsolete CLI-only rules or record the smallest applicable scope and exact recheck evidence. Verify self-install and default template smoke.

## Session

- Created: 01a29d80-08d3-7292-b175-c43a4f8573ff (2026-12-22)

## Notes

Keep app-wide IDE0005 and CS1591 policy unchanged. Current successful CLI self-install still uses the historical workaround.
