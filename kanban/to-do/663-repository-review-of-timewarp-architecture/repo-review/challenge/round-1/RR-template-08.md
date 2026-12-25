# RR-template-08 by grok-4.7 (reviewer-grok)

I'll judge RR-template-08 against the review standards, the finding's evidence, and the cited code on master.

The finding claims four maintainer documents disagree with the tree. I'll check each cited line against master.

RR-template-08 Uphold
All four drifts are in the master tree, the trigger is produced, and the remedy is to edit the documents.

`evals/readme.md:38`, `:45`, `:50`, and `:93` pass `--eval-spec skills/web-api-contracts/evals/eval.yaml`. The tree has `skills/tw-web-api-contracts/evals/eval.yaml` and no `skills/web-api-contracts/`. Line 34 of the same file already uses the real path, so only those four copies fail. `.vally.yaml:11` describes the `nightly` suite as a "Weekly comprehensive run". `.github/workflows/workflow.yml` never runs `vally eval`. Its scheduled nightly job sets `NIGHTLY` and runs `dev template-smoke --matrix --app-tests`, and `dev lint-skills` only runs `vally lint`. `AGENTS.md:75` says each `-model.cs` class model is "Roles today". `goldens/domain-model/` has 13 directories, and each golden header is `Generated from class model '<name>'` (`roles`, `profiles`, `feedback-items`, `feedback-attachments`, `feedback-attachment-bytes`, `agent-human-links`, `ledger`, `principals`, `credentials`, `site-settings`, `principal-role-assignments`, `principal-agent-scope-grants`, `protected-secrets`). `documentation/developer/guides/edit-form-details-copy.md:44` says TimeWarp.State is pinned at `12.0.0-beta.19`. `Directory.Packages.props:264` pins `TimeWarp.State` at `12.0.0-beta.26` (the sibling State packages on the following lines match). The sentence that "the task names" beta.17 is history, not the current pin.

The trigger is produced. `CLAUDE.md` loads `AGENTS.md`, and copying the eval commands hits a missing path. The impact is a failed eval invocation plus stale expectations about a weekly vally run, a single class model, and the State pin. None of the four paths are on the template pack allow-list in `timewarp-architecture-template.csproj`, and `template.json` also excludes `documentation/**`.

The fix stays on the documents: point the eval commands at `skills/tw-web-api-contracts/`, stop describing a weekly vally run that no workflow starts, drop "Roles today", and drop the State version the pin already states.

Status: complete
