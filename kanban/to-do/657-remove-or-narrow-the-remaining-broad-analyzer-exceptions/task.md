# Remove or narrow the remaining broad analyzer exceptions

## Description

After the shipped exception inventory is available, reduce the remaining non-XML, non-IL root and broad production, test, and CLI allowances that lack a current justification.

## Propagation

likely

## Depends on

- 650

## Checklist

- [ ] Use the inventory to group remaining active rules by scope and owner. Check RS0030 Task.Delay uses, culture rules CA1304/CA1305/CA1308/CA1311, CA2016 cancellation, design and DI rules, and stale per-file exceptions.
- [ ] Fix reproducible findings, remove stale allowances, and keep deliberate rule scopes only where the behavior warrants them. Record remaining exceptions and retest conditions with evidence.
- [ ] Verify applicable tests, build, generated smoke and audit. Preserve standard tooling and existing supported behavior.

## Session

- Created: 01a29d80-08d3-7292-b175-c43a4f8573ff (2026-12-22)

## Notes

Exclude the dependency conflict, the nine concrete findings, XML validation, AOT, CLI SDK workarounds, and test Purpose migration tracked separately.
