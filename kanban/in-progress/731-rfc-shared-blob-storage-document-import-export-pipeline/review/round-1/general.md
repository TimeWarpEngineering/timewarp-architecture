# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8857c6598e96fbdc05a9ecca0ac4f771d22741e2..bcb50391b12aa37f19387c266fdd92cfc44dd1d0
- Round: 1
- Axis: general
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/container-apps/web/platform/blobs/memory-blob-store-application.cs:142

Violation, produced. The default value of the public BlobName struct bypasses Create and gives both segments null. Every store operation accepts that value as the same malformed key, such as feedback//. Reject uninitialized names centrally before deriving the storage key, or use a reference type with enforced construction. Add tests covering default names across put, read, exists, and delete.

### M2 — Severity: bug — Status: open

- Location: source/container-apps/web/platform/blobs/memory-blob-store-application.cs:136

Violation, produced. Put, delete, and put again under the same name accepts different bytes under an existing receipt's key. This breaks BlobReceipt's stated write-once guarantee and allows a later read of the old key to return unrelated content. Preserve retired names or use immutable object versions and enforce the same contract across adapters. Add a regression test that deletes an accepted object and attempts replacement with different bytes.

### M3 — Severity: bug — Status: open

- Location: source/container-apps/web/platform/blobs/memory-blob-store-application.cs:153

Violation, produced. ReadBoundedAsync requests the entire rented buffer even when only a few bytes remain under MaxBytes. An oversized upload can consume a full pooled buffer beyond the policy boundary before rejection, contrary to the resolved bounded-read contract. Limit each read to the remaining allowance plus one overflow-detection byte. Test a counting, non-seekable stream at the exact limit and above it.

### M4 — Severity: bug — Status: open

- Location: kanban/in-progress/731-rfc-shared-blob-storage-document-import-export-pipeline/rfc/rfc.md:57

Violation, produced. The task requires attachment disposition and nosniff for untrusted downloads. Invariant 2 allows any feature to designate a sniffed type as inline, which broadens the existing Feedback image exception into platform policy. Require attachment for untrusted downloads and explicitly distinguish the existing verified image-display path. Carry the boundary into the adapter child with response-header tests.

### M5 — Severity: bug — Status: open

- Location: kanban/in-progress/731-rfc-shared-blob-storage-document-import-export-pipeline/rfc/rfc.md:282

Violation, produced. The resolution assigns the CSV upload signature rule to CsvFormula, whose implementation only processes spreadsheet formula prefixes. It performs no NUL or HTML, script, or SVG content checks. The import child also omits that validation from its checklist. Correct the ownership statement and require the import child to supply the byte-level signature policy before storage, with rejection tests for those inputs.

### M6 — Severity: bug — Status: open

- Location: kanban/in-progress/731-rfc-shared-blob-storage-document-import-export-pipeline/work.md:25

Violation, produced. The branch changes generated application source, shipped skills, CSS, and the template version. The validation record covers the repository build and targeted tests but omits dev template-smoke and dev check-version. Record both gate results, including SmokeDefault and SmokeNoPostgres, to establish that the generated applications compile and their package pins agree with the template version.

## Reviewer notes

Reviewed the original requirements, implementer restatement, five RFC decisions and ballots, three child specifications, platform contracts, memory provider, document helpers, tests, shipped skills, CSS, and validation record. The restatement matches the task. The screenshot's Print paper and ink heading accurately describes the swatch, and its copy identifies both computed values. Its placement above Home makes it recognizable as a diagnostic demonstration. The technical copy belongs in evidence rather than a shipped home page. The diff adds only the tokens, and the report route remains assigned to child 731-003. The recorded gates pass where supplied. Six findings remain open concerning storage invariants, upload and download rules, and generated-template validation.
