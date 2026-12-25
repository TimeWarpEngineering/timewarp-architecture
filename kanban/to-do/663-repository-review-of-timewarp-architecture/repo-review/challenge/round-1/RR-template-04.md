# RR-template-04 by grok-4.7 (reviewer-grok)

I'll judge only RR-template-04 against the review standard, the finding, and the cited code. Reading those sources first.

The finding claims shipped skills point at monorepo-only files and commands. I'll check those citations against the template pack and the master tree.

The citations match the skill text. Next I will check what the template actually packs, and whether those commands and paths exist in a generated app.

RR-template-04 Uphold
The trigger is produced. `.template.config/template.json` ships `skills/` (only `skills/**/analysis/**` is excluded) and drops the commands and trees those skills name: `regenerate-generated-command.cs`, `template-smoke-command.cs`, `source/analyzers/**`, `source/foundation/**`, and `goldens/domain-model/**`. A generated app therefore contains the skills and not the targets.

The cited instructions are in the packed text. `tw-feature-placement` at lines 207, 415–417 and 432–434, and `tw-web-api-contracts` at line 70, tell the agent to edit `feature-filename-grammar.json` and run `dev regenerate-generated`. That JSON sits under the excluded analyzer tree, and the Nuru route is the excluded command file. `tw-aggregate-pattern` at lines 213, 235, and 310 sends the agent to `goldens/domain-model/…` and the same command. `tw-slice-isolation` at lines 221–222 and `tw-aggregate-pattern` at line 463 name `source/analyzers/…/slice-isolation-analyzer.cs` and `source/foundation/…/aggregate-db-context.cs`; both roots are excluded, and the app gets `TimeWarp.Architecture.Analyzers` and `TimeWarp.Foundation.*` as packages. `tw-dev-cli` at lines 93–94 runs `dotnet add` against `tools/dev-cli/dev.csproj`. This repo has no such project; the CLI is the runfile `tools/dev-cli/dev.cs` (same skill, lines 27–28). Nuru’s dev CLI is the same runfile shape. `dev template-smoke` is the excluded route named at `tw-brand:146`, `tw-feature-placement:275`, `tw-deploy/references/release-deploy.md:28`, and the co-located runfiles reference. Those sentences are descriptive, and the route is still absent.

`tw-dev-cli/workflow.md:31` and lines 93–94 say a release is `clean → build → pack → push` and that this repo packs 6 `TimeWarp.Foundation.*` packages plus the template. `workflow-template-release.cs` does not clean, build, or test; it pushes the master run’s `Packages-*` artifact. `release-packages-tests.cs` fixes that set at 12 packages, 5 of them `TimeWarp.Foundation.*`, plus the template. In a generated app the mismatch is sharper: `workflow-command.cs` refuses release mode, and `.github/app-workflows/workflow.yml` deploys with `dev deploy` and runs no CI on a published release. The flow copy of this skill matches those passages, so correcting `tw-dev-cli` there first is the right place.

`goldens/ingress/WebServerApiRoutePrefixes.g.cs` is not in the exclude list, so a bare `goldens/` is too wide. The skill paths that miss are `goldens/domain-model/…`. Shipped `feature-filename-grammar.g.props` files do not restore the excluded JSON or the regenerate command. Marking or moving the monorepo-only passages is the document fix the evidence policy calls for. A lint that demands every path named in `skills/` exist in the app would also flag files the skill tells you to create; that only narrows the recurrence, and it does not change the finding.

Status: complete
