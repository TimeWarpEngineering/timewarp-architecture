## Session

- Fix pass 2 addressed M1–M4 on 2026-12-23.
- Filed by Codex on 2026-12-22.
- Implemented under ganda task work on 2026-12-23 (Codex, uncapped).
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-23T09:36:32Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session ad058322-cf0c-4369-88ff-e0b52ceef738, max-turns 80, artifacts verdict.json — 2026-12-23T09:39:27Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-23T10:01:20Z

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
## Notes

The work is specified in task.md and comes from dogfooding the published Architecture template with the Ganda factory baseline.

## Goal (implementer restatement)

A normal factory-initialized application importing the released five-feature Architecture template failed before first green build. Add a reproducible consumer smoke at that integration seam.
- Exercise the real factory baseline and existing generated-app smoke in a fresh disposable local checkout with all five flags. Simulate the scaffold without creating a live GitHub repository or needing credentials.
- Preserve existing kanban data and Git configuration through import. Verify dev self-install, zero-warning build, representative tests, and standard Ganda audit with no hand exemptions or bypass.
- Handle intentional Architecture policy including the task 562-001 CS1591/IDE0005 pairing through a supported mechanism with auditable provenance. Keep genuine compiler and audit failures visible.
- Prove the check catches a reproduction of the beta.44 onboarding failure and passes with the supported workflow. Reuse existing template smoke and document the local proof entry point.

## Results

Added a local smoke for importing the five-feature template into a Ganda factory repo. It reproduces the beta.44 CLI collision, replaces the scaffold CLI, supplies the two commands Ganda requires and imports reviewed suppression counts for generated paths from the matching Architecture commit. It verifies the existing board and Git config survive the import. The release guide documents the command and prerequisites.

Task 661 tracks whether Architecture ships both commands and samples or Ganda exempts apps that publish no packages. Remove the copy and sed workaround when that decision lands. Bash isolates the Git environment and GitHub shim across the expected self-install failure and CLI replacement. The wrapper depends on TemplateSmokeRunner’s hive and SmokeDefault output paths.

The released-version check prompted the move from 2.0.0-beta.46 (already tagged) to 2.0.0-beta.47 in source/Directory.Build.props.

### How to validate

Smoke with `bash documentation/developer/guides/factory-smoke.sh` from the repository root. At commit `d564ccc833a745fed3cda764bb99953318e0c729` this single command exited 0 and printed `Factory import smoke passed` as its final line. Expect the naive overlay to fail on verify-samples-command.cs, then a clean consumer build, passing tests, a clean final audit and `Factory import smoke passed`.

- `./bin/dev build` passed with zero warnings and zero errors.
- The SmokeDefault leg passed. The web, API and common aggregators passed 695, 14 and 18 tests respectively.
- Generated `source/container-apps/web/features/admin/roles/create-role/create-role-tests.cs` passed 6/6 standalone.
- Generated `source/container-apps/web/features/hello/hello/hello-tests.cs` passed 4/4 standalone.
- Generated `source/container-apps/api/features/weather-forecast/get-weather-forecasts/get-weather-forecasts-tests.cs` passed 5/5 standalone and passed via `./bin/dev test` after factory import.
- `bash -n documentation/developer/guides/factory-smoke.sh` passed. No Jaribu files changed in this pass.
- The overlay failed as expected with CA1515 and TWA0053. The corrected import preserved the board and Git configuration and passed the XML and IDE0005 assertions.
- Consumer `ganda repo init` and `ganda repo audit` passed with one initial CI coverage warning. After import `ganda repo audit --fix` and final `ganda repo audit` each passed 43 checks with zero warnings.
- Consumer `dotnet run --file tools/dev-cli/dev.cs -- self-install`, `./bin/dev verify-samples` (empty samples) and `./bin/dev build` passed with zero build warnings or errors.

- Repository `ganda repo audit --fix` passed 46 checks with zero warnings.

### Review disposition

Outcome: accepted-exceptions after 2 rounds, effort 1, reviewer roster general. No finding is open.

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 1 |
| nit | 0 | 1 | 1 |

- M1 (recorded end-to-end run), M2 (follow-up task 661) and M4 (wrapping and version note) are fixed.
- M3 is wontfix. The smoke stays in Bash, with the reason in the script header and above in Results.
- M5 is wontfix here. Task 661 still has the blank template body, and that card is outside this branch. Write its description and checklist before launching it.

Files: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md` (written by the host) and `review/disposition.md`.

### Evidence boundaries

- **Proved** none.
- **Empirical checks** The installed 2.0.0-beta.44 template overlay and the current pack both failed self-install with CA1515 and TWA0053 on the factory sample stub. The successful run used the current pack and Ganda beta.40. Board comparison and Git config byte comparison passed.
- **Trusted assumptions** The public visibility fixture represents a public repository. The committed suppression policy is the approved upper bound. Third-party dependencies need public NuGet access or a populated cache.
- **Out of scope** GitHub provisioning, private runners, release, authentication and flag-off variants.
