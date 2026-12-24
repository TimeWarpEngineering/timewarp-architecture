## Goal (implementer restatement)

Make `/tw-agent-context-regions`, `/tw-slice-isolation` and `/tw-web-api-contracts` available through CodeAlta’s skill menu across providers.
- Reproduce the failure and record the reason shown under Settings → Skills → Needs attention, or isolate the failing metadata with a minimal test.
- Correct the source headers in `skills/tw-agent-context-regions/SKILL.md`, `skills/tw-slice-isolation/SKILL.md` and `skills/tw-web-api-contracts/SKILL.md`. Keep the existing names, activation cues and instructions usable across harnesses. Leave Ganda-managed copies untouched.
- Run `./bin/dev lint-skills`. Validate the candidate files in CodeAlta using a temporary skill folder or a synced target that contains the fix.
- After reload, confirm each name resolves with `alta skill show` and appears in the slash picker. Record the results and how to reproduce them in `work.md`.

## Session

- 2026-12-24, task 671 implementation in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-24T07:26:01Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 8f80c162-5fca-415a-9c8d-080efe1d5af2, max-turns 80, artifacts verdict.json — 2026-12-24T07:27:48Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-24T07:33:15Z

## Discovery check

CodeAlta Desktop 5.4.1 reported `unknown-frontmatter-field` with “Unknown top-level frontmatter field 'when-to-use'.” for each original in a temporary profile. The in-process `alta skill show` returned descriptors with `isValid=false` and `isModelVisible=false` for these invalid files. The original report saw `skill.notFound` in a session. The installed copies matched the original source files byte for byte and were left untouched.

After restarting the temporary profile with the three corrected files, the following checks passed in New chat before selecting a provider.

| Skill | alta skill show | Slash picker |
| --- | --- | --- |
| tw-agent-context-regions | valid and model-visible | /tw-agent-context-regions |
| tw-slice-isolation | valid and model-visible | /tw-slice-isolation |
| tw-web-api-contracts | valid and model-visible | /tw-web-api-contracts |

The existing size advisory for tw-web-api-contracts remains nonblocking. No provider requests were sent.

## Results

Restore CodeAlta discovery for the agent context, slice isolation and web API contract skills by using the supported `when_to_use` header key. All three retain their original names, activation cues and instructions.

Review finding M1 extends the same key correction to five skills shipped in generated apps (`tw-aggregate-pattern`, `tw-deploy`, `tw-dotnet-diagnostics`, `tw-feature-placement` and `tw-mock-response-factory`). Only the header key changed. The desktop checks above cover the three managed skills.

### How to validate

- Smoke — Copy the three skill directories in the table from `skills/` into a fresh profile's `skills/` folder. Start or restart `alta --profile <absolute-profile-path> --mcp-port <unused-port>`. Use Desktop's MCP `alta` tool with `{"args":["skill","show","<name>"]}` for each name. Open New chat and type `/`.
- Expect — Each descriptor points to the temporary copy and has `isValid=true` and `isModelVisible=true`. All three commands appear in the picker. Changing only the key back to `when-to-use` and restarting reproduces the parser error.

### Gates

The initial implementation and M1 fix pass both produced the following results. A byte comparison against the pre-fix commit confirmed exactly one key substitution per additional file. No skill header retains `when-to-use`.

- `./bin/dev build` passed with 0 errors and 0 warnings.
- No production code or test files changed. No standalone test runfiles apply.
- `./bin/dev lint-skills` passed for all 17 skills and both evaluation files.
- `ganda repo audit --fix` passed with 44 checks, 0 failures and one unrelated notice about task 663 being off origin-home.

### Review disposition

Clean after two rounds at effort 1 (general reviewer). M1 (suggestion) is fixed. Final open count is 0, with no `wontfix`. Records are `review/review-framework.md` and `review/round-2/merged.md`.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
