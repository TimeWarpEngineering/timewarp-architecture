# RR-tests-10 by grok-4.7 (reviewer-grok)

I'll judge only RR-tests-10 against the review standards, the finding's evidence, and the cited code. Reading those sources first.

The claim is that the clean-sandbox scenario is outside every compile and test gate. I'll check that folder, the build and test selectors, and the template exclusion against master.

RR-tests-10 Uphold

The clean-sandbox runfile is a real test, and no build, test-project, or CI gate compiles or runs it.

`tests/tools/architecture-start-sandbox/` holds three files and no project. `architecture-start-sandbox-tests.cs` is a Jaribu runfile (`#:package`, `#if !JARIBU_MULTI`). It includes `../architecture-start-tests/architecture-start-use-cases.cs` and `../../../tools/dev-cli/services/git-new-repo.cs`. `timewarp-architecture.slnx` lists `architecture-start-tests` and `dev-cli-tests` under `tests/tools/`, and it has no sandbox project. `dev build` builds that solution, then every `tests/**/*.csproj` the solution omits, then `tools/dev-cli/dev.cs` (`build-command.cs` Design, `BuildAsync`). `dev test` and `dev workflow --phase test --group fast|integration` select those `*.csproj` projects (`dotnet-test-arguments.cs` `TestProjects`, `.github/workflows/workflow.yml` ci job). The nightly job is `dev template-smoke --matrix --app-tests`. None of those paths name this runfile. `.githooks/`, `evals/`, and `skills/` do not either. `.template.config/template.json:64` excludes the folder from generated apps.

`dev test <file>` can run it, because `TestFileSelection` treats the `JARIBU_MULTI` guard as a runfile (`test-command.cs` `RunFileAsync`). No workflow passes that path.

Trigger. Produced. `architecture-start-use-cases.cs` is compiled by `architecture-start-tests` (fast group). `git-new-repo.cs` is compiled by the dev CLI runfile and by `dev-cli-tests.csproj`. The sandbox is a third compilation, with only Jaribu, Shouldly, Ramani.UseCases, Amuru, and Amuru.Tools. `git-new-repo.cs:24-25` says the include is why that file stays on the BCL and TimeWarp.Amuru. A change that still builds in the other two units can fail this one, and the 2-hour `CleanDirectory_Should_RunEveryScenario` (`Timeout(7200000)`) is the only method that runs the twelve scenario ids on `ArchitectureStartUseCases.Maps`.

Impact. `EveryUseCaseAndExtend_Should_NameASandboxScenario` checks that those ids are named and unique. It does not run them. The runfile also calls `dev template-smoke` (90-minute timeout) and then `dev test --project timewarp-testing` in the smoke app, which CI already runs. The file checks around that call are the part CI does not run: an empty template hive, the NorthwindTraders flag set, the git commit and toplevel, the live SDK probe, the `ProductName` edit, and the skill files.

Counterexamples that do not remove the gap. `template-smoke` already packs, installs into its own hive, generates, checks template-only exclusions, renames the solution in `build-command.cs` and `test-command.cs` (`template-smoke-solution-file.cs`), and calls `GitNewRepo.InitAsync`. That covers part of the runfile. It does not compile this runfile or execute `CleanDirectory_Should_RunEveryScenario`. `git-new-repo.cs:15` and `:24` name the sandbox, so the sentence that only `template.json` names it is too narrow. Those lines are comments, not a compile or a CI step. The support file's Design region records why this pass calls smoke and skips `dev test --group fast`. It does not name a gate.

Remedy. Keep the choice the finding gives. Delete the runfile once every scenario it alone still proves sits in `template-smoke` or in `architecture-start-tests`, which already runs in the fast group. If a scenario stays here, compile this runfile in `dev build` the same way as `dev.cs`, and run it on a schedule that does not nest another full `dev template-smoke` under the nightly smoke. A gate that compiles every file-based program would catch the same miss.

ORACLE_RESULT: Done

Status: complete
