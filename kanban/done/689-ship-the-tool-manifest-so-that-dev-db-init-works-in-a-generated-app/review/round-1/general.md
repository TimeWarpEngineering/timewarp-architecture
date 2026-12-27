# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 006b7923aa8544dce82666ee3c62fb8f99f8c500..75c4437b1717088318bca11b53562a0e763c165f
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings

No findings on this axis.

## Reviewer notes

I reviewed the full product diff against the task, the goal restatement, the repository review's RR-template-01 challenge and the code the change reaches. No findings.

Pack and flags: the csproj maps app-tools.json to .config/dotnet-tools.json. The template.json exclusion sits in the existing (!postgres || !web) block, next to the db command files, so the manifest and its only consumer ship together. The smoke checks both the present and absent cases.

Version agreement: the package test reads the real pack items and requires isRoot and dotnet-ef as the only tool. It compares the whole entry with this repository's manifest. The pull request build rule builds for any path it does not list as non-build, so a change to .config/dotnet-tools.json alone still runs that test.

Smoke isolation: the empty isRoot manifest is written before any app is generated. The recorded baseline shows `dev db init` failing with it in place and no shipped manifest, which proves the isolation works.

Commands: init checks for the manifest only when it has to scaffold, so repeated init on an app with history still succeeds. add-migration checks before the history gate and skips the check for --dry-run, which needs no tool. Accepting dotnet-tools.json at the repository root matches the SDK's other manifest location.

CI lists and skill: the push path filter and TemplateRootFiles both include the file, and the existing test enforces both. The diagnostics skill text agrees with the shipped manifest.

Record: Results and How to validate cover every requirement. The missing-manifest message was verified by hand only.
