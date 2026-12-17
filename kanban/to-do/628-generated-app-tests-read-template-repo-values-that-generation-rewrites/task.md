# Generated app tests read template-repo values that generation rewrites

## Description

`Agent_Skill_Digests_Should_Match_The_Served_Bytes` in
`tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs` reads
`/.well-known/agent-skills/index.json`, fetches each skill `url`, and asserts that the SHA-256 of
the served bytes equals the index `digest`. In template smoke it fails some runs and passes others
on the same code:

- Nightly run 49865571764 (2026-12-16, master `d4cd66b91`, template-smoke flag-off matrix): two
  failures in web-server-integration-tests. Both expected
  `sha256:57b17b141288bb6b6f306e484574ab4bd547cf76a5b1c5a31de2dff0750468f1` and got
  `sha256:943a269482070d2bacbfb9809550aa94fd656a1dcbaf3e2d32e46697d19f47fe`.
- The task 615 merge run on master failed template-smoke on the same test (with
  `Description_Attribute_Should_Reach_The_Document`); later runs passed.

The index digest and the served bytes disagree for one skill, so either the digest is computed from
different bytes than the ones served (another file, a different stage, line endings, a rewrite at
request time), or the served file changes between index build and request (a shared output folder
written by another variant or test in parallel). A test that fails on unchanged code is a broken
gate: it teaches people to rerun red runs.

## Requirements

- Find the root cause from the run logs and the code that builds the index and serves the skill
  files. Name which skill URL mismatched and why the bytes differ.
- Fix the cause so the digest is computed from exactly the bytes that are served. Do not retry,
  skip, or loosen the assertion.
- The assertion message names the URL (it already passes `url`); keep that.
- If the cause is shared state across smoke variants or parallel tests, isolate it and say so in
  the Design region of the file that owns it.

## Checklist

- [ ] Pull the failing logs (run 49865571764 and the 615 merge run) and identify the mismatched URL and variant.
- [ ] Trace where the index digest is computed and where the skill bytes are served.
- [ ] Reproduce, or show by code why the two can differ.
- [ ] Fix the root cause; no retry or skip.
- [ ] `./bin/dev build`, the agent readiness test file, and `./bin/dev template-smoke --matrix`.

## Propagation

likely

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-17)

## Notes

- Seen twice in two days (task 615 merge run, nightly 2026-12-16). Push and PR runs on master have
  passed it since, so it is intermittent, not a steady break.
