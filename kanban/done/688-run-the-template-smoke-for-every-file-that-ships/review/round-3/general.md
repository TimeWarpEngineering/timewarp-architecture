# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 71d11683280d22e3d65ab3df7c2b53dbee890b60..af195c2b41a02dc7c75ea5b873436abafd7b5ad2
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/tools/dev-cli-tests/shipping-source-scan.cs:81

Violation, now fixed. Deleting the six template.json excludes had widened the name-guard scan to files that never ship, such as old smoke output under artifacts/. Fix checked in 020ae87bf: ShippingSourcesAsync takes its files from the package's evaluated _PackageFiles items through the shared TemplatePackageFiles.ReadAsync, then applies the remaining unconditional excludes. The directory walk and its pruning code are deleted. Recurrence: ShippingSources_Given_ asserts that no scanned path starts with artifacts/, goldens/ or tools/agent-identity-cli/, and still asserts that the dev CLI and the contract fixture are scanned. Both Design regions match the new behavior.

## Reviewer notes

Reviewed the changes since round 2 (71d116832..af195c2b4): shipping-source-scan.cs, the new template-package-files.cs, the two tests that use it, and the work.md record.

M1: fixed. The scan's input is now the package's evaluated items, filtered to .cs and .razor files and then by the unconditional excludes. Excludes are matched against the path inside the template, which is how template.json writes them. The package project already leaves out bin and obj, so dropping the scan's own bin and obj skip loses nothing. The files no longer scanned are ones that do not ship, so the check is not weakened. An empty package list cannot pass, because the test still requires the dev CLI entry point and the contract fixture to be scanned.

Shared helper: the MSBuild query moved without a change in behavior, and the path coverage test keeps its assertions, including the two stamped files. The new file sits under tests/tools/dev-cli-tests/, which template.json excludes, so it does not reach generated apps.

Restatement: it matches the task, so there is no misread to record. The recorded results cover this fix.

Conclusion: no open findings.
