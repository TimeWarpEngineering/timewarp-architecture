# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 00f5251c8af9bbdcc67b43f3b6f8f462880412fa..600fbc43afa52144dc562ac37912520f5a89ee2a
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings

No findings on this axis.

## Reviewer notes

Reviewed the full product diff (template csproj, factory-smoke.sh, releasing.md), the task, the goal restatement, the recorded Results, and the implementer's saved smoke and audit logs.

Correctness: the new pack target follows the existing Directory.Packages.props stamping target. It reads the root .editorconfig, inserts the two keys under the single [ganda.audit] header, escapes the text, and packs the copy from obj. The root file was removed from the static content list, so it is not packed twice. The pack fails if the [ganda.audit] header is missing. A diff of the root file against the generated SmokeDefault file shows only the four task 661 lines plus the normal namespace rename.

Smoke script: the three task 658 workarounds are gone. The overlay reproduction, staged import and reviewed suppression handling remain. The script checks that the monorepo has no dev-cli-capabilities keys and that the app has exactly the two expected ones, before the audit fixer runs. The negative controls run after the clean audit, require exactly one failure with the named command, and restore the files afterwards.

Checks not weakened: the exemptions apply only to generated apps, carry a stated reason, and match template.json and the dev-cli props, which already leave these commands out of apps. All other required commands stay enforced, as the clean control shows.

Documentation: releasing.md matches the script and names the Ganda change it needs. No workflow runs a Ganda audit, so the CI statement in work.md holds.

Conclusion: no findings.
