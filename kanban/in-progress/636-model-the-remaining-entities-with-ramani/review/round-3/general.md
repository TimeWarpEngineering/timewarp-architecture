# Round 3 — general

2026-12-18 · Effort 1 · c11bcc8e0..ee9570a74

## Summary

The fix changes a Design comment and three child specifications. The task and restatement agree on keeping behavior changes outside this RFC. Both outstanding findings are resolved.

## Evidence

- M4. In feedback-attachment-domain.cs lines 118–131, Link rejects an empty item ID and accepts no caller identity. In ef-feedback-attachment-store-infrastructure.cs lines 76–98, the conditional updates bypass both instance methods. TryLinkAsync checks the owner and unlinked state. The revised Design and 636-004 proof now assign each rejection to the correct path.
- M5. Compared 636-002 and 636-005 with domain-class-reader.cs lines 308–312 and 351–358 and the skill's two lists. Both children now specify which reader refusals to lift and which missing facets require generated output assertions. They preserve unrelated diagnostics.
- The recorded fix-pass build, mapping test and audit cover the comment-only source change. Earlier skill lint remains applicable because this delta leaves the skill unchanged.

## Issues

No new findings.

## Verification

The two bulk updates use ExecuteUpdateAsync. Only the link update filters by owner. The reader rejects non-single multiplicities other than 0..1 before evaluating value-object rules. The revised 636-002 proof retains the non-string rejection while 636-005 covers the separate optional and derived cases.
