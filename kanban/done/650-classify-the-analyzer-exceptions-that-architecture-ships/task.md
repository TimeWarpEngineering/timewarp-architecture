# Classify the analyzer exceptions that Architecture ships

## Description

The beta.44 dogfood exposed deliberate Architecture policies, SDK workarounds, and ordinary cleanup mixed together. Establish a maintainable inventory for exceptions that ship in templates or generated applications.

## Propagation

template-only

## Checklist

- [x] Compare the released beta.44 package, its tagged audit baseline, and real generated output with the current template, counting rules by effective path and scope.
- [x] At the existing policy or directive owner, record the diagnostic, scope, owner, and justification. Classify it as deliberate policy, toolchain workaround, cleanup debt, or unknown pending investigation.
- [x] Give each temporary or unknown rule an actionable tracking task and evidence for when to recheck or remove it. Keep a single rationale for repeated runfile exceptions without duplicating it in each file.
- [x] Verify the inventory against actual audit findings and generated output. Add a check or reproducible review method to catch unclassified carryover.

## Session

- Created: 01a29d80-08d3-7292-b175-c43a4f8573ff (2026-12-22)

## Notes

Use beta.44 as the observed release and keep the ongoing record tied to current source. Preserve the XML documentation decision in task 562-001. Avoid broad exemption changes in this task.
