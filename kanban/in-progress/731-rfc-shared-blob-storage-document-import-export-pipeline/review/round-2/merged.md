# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: bcb50391b12aa37f19387c266fdd92cfc44dd1d0..2ea795204bf5920c1d19e167864b8f54ce38fbf8
- Round: 2
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 6 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/blobs/memory-blob-store-application.cs:153

Violation, produced. Default BlobName values previously bypassed construction checks. Central validation now rejects them before key construction, with regression coverage for put, read, exists, and delete.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/blobs/memory-blob-store-application.cs:101

Violation, produced. Deleted keys previously allowed replacement bytes under an existing receipt. The store now retires deleted keys under the same lock used for insertion. A regression test verifies that replacement is rejected, and the adapter child carries the retirement requirement.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/blobs/memory-blob-store-application.cs:166

Violation, produced. Oversized uploads could consume a full pooled buffer beyond the policy boundary. Each read now requests at most the remaining allowance plus one byte. Non-seekable stream tests cover exact and excessive lengths.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/731-rfc-shared-blob-storage-document-import-export-pipeline/rfc/rfc.md:57

Violation, produced. The original inline allowance weakened the untrusted-download requirement. The corrected invariant requires attachment and nosniff, limits inline display to Feedback's verified images, and assigns response-header tests to child 731-001.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/731-rfc-shared-blob-storage-document-import-export-pipeline/rfc/rfc.md:286

Violation, produced. CSV byte validation was incorrectly attributed to CsvFormula. The corrected resolution assigns pre-storage signature validation to child 731-002, including rejection tests for NUL and HTML, script, and SVG prefixes.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/731-rfc-shared-blob-storage-document-import-export-pipeline/work.md:43

Violation, produced. The validation record previously omitted version and generated-template checks. It now records successful check-version and template-smoke runs, including SmokeDefault, SmokeNoPostgres, and all eleven generated platform pins.

## Evidence

- evidence/tokens.png

## Reviewer summary

Round 2 is clean. All six prior findings are fixed, with no new findings. Reviewed the fix delta, regression tests, RFC corrections, child checklists, and screenshot. The recorded build, targeted tests, version check, template smoke, skill lint, and audit passed. No gates were rerun. Recorded the disposition in work.md and left it unstaged for the host.
