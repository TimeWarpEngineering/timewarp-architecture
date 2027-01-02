# Upgrade a generated application

Run from the Git root with Git and the .NET 11 SDK. Use the installed `dev sync`,
or `sh .sync/dev sync` on a fresh clone (Git Bash also works). Both use the
versioned TimeWarp.Sync NuGet tool bundled in .sync. Commit that package.
Neither restores the app. The bootstrap runs from the temporary directory.
Use only trusted releases and keep the SDK and Git versions fixed across a run.

Set `SYNC_FEED` to an absolute directory outside the checkout containing the exact
original and target template nupkgs, named TimeWarp.Architecture.VERSION.nupkg.
Use immutable release packages, never repacks under the same version. No intervening
releases are needed. Installation and generation use disposable private SDK homes.

1. Run `dev sync status` to compare generated paths with the recorded original.
   Inspect `.sync/baseline.json` and any explicit deviations in `.sync/keep`.
2. Run `dev sync diff 2.0.0-beta.46` with your target version. Review the
   path diff (A adds, D deletes, M modifies). For content review compare the
   two trusted releases or generate them separately with the recorded options.
   Local contents and conflict hunks stay out of reports. Use a branch and commit
   changes to affected files first. Other staged, unstaged and untracked work
   can stay in place. Avoid concurrent edits.
3. Resolve each conflict or protected decision explicitly. Check both ends of
   renames and local moves. Manually port desired changes into the instance,
   preserving IDs, secrets, configuration, data and migrations. Commit those
   edits. To retain an instance file or its absence add its exact relative
   slash path on a line in `.sync/keep` and commit. Either end retains a whole
   rename. Include any custom sensitive paths before preview. Review this list
   each release and remove exceptions when they no longer apply. Repeat diff.
4. Run `dev sync apply 2.0.0-beta.46 PREVIEW` with the printed preview hash.
   It checks the inputs again and writes clean affected paths without staging.
   Record the result hash. Review `git diff` and `git status`, including new
   files. Build and run instance tests. Commit only the reviewed changes.
   To abort before committing, restore just the listed tracked changes from
   HEAD and remove only new files you confirmed came from this apply. Do the
   same after an interruption, then preview again. Never reset the whole tree.
5. Run `dev sync verify 2.0.0-beta.46 RESULT`. This checks the committed
   affected paths against the planned result before updating the baseline.
   Commit the baseline separately. If verification fails, inspect the changes,
   restore the planned result or explicitly resolve and preview again.

## Selective ports

Continue the task-by-task ledger in kanban/readme.md between upgrades. A
generation version makes no claim about upstream tasks. Unlisted tasks remain
open for review. First commit the ledger with the fork's actual
`Baseline: task NNN / commit <sha>` line and table as shown in kanban/readme.md.
After testing a port, commit its evidence file and
include an exact `Upstream: timewarp-architecture#215` line in the committed
instance task. Review the most recent commit touching that path with
`git log -1 -- source/example.cs`. Its hash goes in the ledger even if a later
commit lands the task. With the file still matching HEAD, run
`dev sync port 215 kanban/done/072-port/task.md source/example.cs`.
This checks the task link and committed file change and records the instance
task, commit and path. The human reviewer verifies the change's meaning.
Review and commit the ledger. Other deferred rows stay open. Keep n/a reasons
and the original fork task boundary in the ledger independently.

## Upgrade the sync engine

If a release adds an unsupported parameter, generate a temporary app from a
trusted release supporting both versions. Copy its `.sync/dev` and matching
`.sync/TimeWarp.Sync.*.nupkg` into the instance and commit them. Preserve
`.sync/baseline.json` and `.sync/keep`. Use `sh .sync/dev sync` until you also
port the matching launcher in `tools/dev-cli/dev.cs` and reinstall the CLI.
Follow the newer sync.md for any additional inputs and preview again.

## Existing applications

Copy the .sync launcher and tool from a current generation. Recover the exact
release and generation name from the fork, all effective flags, the original
web and AppHost UserSecretsId GUIDs and the ingress port from generation evidence.
Never enter secret values. Use the generated baseline as a schema, with string
values for version, name, webId, hostId, ingress-port, api, grpc, web, postgres
and yarp. Include tenancy for releases that offer it. Older releases upgrade
with tenancy disabled. Save the candidate outside the checkout. If evidence is missing,
recover it before proceeding. Run `dev sync rebaseline ../candidate.json`,
inspect the deviations and repeat with the preview hash as the last argument.
Only baseline metadata changes. Commit it and record deliberate exceptions
separately. No ledger dispositions are inferred.
