# RR-dev-cli-08 by grok-4.7 (reviewer-grok)

I'll judge only RR-dev-cli-08 against the review standard, the finding text, and the cited code.

The push diff is at line 245. I'll check how that path list is classified and whether a rename out of a product folder can turn CI off.

RR-dev-cli-08 Revise

The push diff at `tools/dev-cli/endpoints/workflow-template-repository.cs:245` is `git diff --name-only before after` with no `--no-renames`. Git's default `diff.renames` is on, and this repo does not turn it off, so a detected rename is printed only at the new path. The pull-request path does not do that. `Directory.Packages.props` pins `TimeWarp.Nuru.DevCli` 4.0.0-beta.30, and that package's `ListChangedPathsAsync` passes `--no-renames`. Its Design region says why: with rename detection on, a move from `source/` into `documentation/` would skip the build. `documentation/**` is a default non-build root and `source/`, `tests/`, `tools/`, and `msbuild/` are protected, so a path list that contains only the new path makes `PullRequestBuildClassifier.RequiresBuild` false and `WorkflowPathClasses.Classify` sets `ci=false`. `workflow.yml:183` then skips ci-group.

That chain is real only after the workflow has started. A push whose only new path is under `documentation/` is not on the allowlist at `workflow.yml:77-94`. The comment at lines 75-76 says a docs-only push gets no run. GitHub builds that filter from a two-dot changed-file list. If that list is only the new path, classify never runs, and `--no-renames` does not bring the run back. A pure move into a non-build path that is on the allowlist does start the workflow and then hits this bug: `skills/**` and `evals/**` are in both `workflow.yml` and `dev.jsonc` `nonBuildPaths`.

History supports the constructed label for a product-to-docs move. From 2024-05-20 through `37b12c95` there is no rename from `source/`, `tests/`, `tools/`, or `msbuild/` into `documentation/`, `kanban/`, `assets/`, or `notes/`. The 2024-05-19 reorg is `e09351b5a`. Renames that stay under `source/` still show only the new path, and that path still builds.

The impact line is too wide. When classify does run and sets `ci=false` on master, tests do not run, but `ReleasePackages.OutputLines` sets `pack` when the run stages packages and ci is off (`packOnly = stages && !ciRuns`). pack-only then builds and packs, or carries an earlier artifact forward. A content change below git's 50% rename threshold lists both paths, so ci stays on. The pull request is classified with both paths.

Corrected claim: Violation, constructed. The master push diff omits `--no-renames`, so a detected move out of a protected root is classified only at its new path. If that path is non-build, ci-group does not run. This is reached when the push workflow has already started, including a pure move into `skills/**` or `evals/**`. A pure move into `documentation/` may never start that workflow, because `documentation/**` is not on the push path list. On master, pack-only can still compile and pack. The pull request still sees both paths. No such cross-root rename is in history after `e09351b5a`. Fix: pass `--no-renames` on the push diff. That does not start a push the path filter drops.

Status: complete
