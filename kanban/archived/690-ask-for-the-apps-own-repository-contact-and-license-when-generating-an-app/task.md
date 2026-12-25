# Ask for the app's own repository, contact and license when generating an app

## Closed: will not be done

Steven decided on 2026-12-25 that this task is not needed.

- He is the template's main user, so his name and the Unlicense are the defaults he wants.
- Only the repository address has to change for each app. `ganda repo audit --fix` will correct it, through a separate task in timewarp-ganda that extends the `nuget-package-urls` check.
- Creating an app asks no questions and gets no template parameters for this.

## Description

A generated app keeps this template's repository address, author and license. Its API document and its version dialog then publish them as the app's own, so a private product can state that it is in the public domain and send people to this repository.

Findings: RR-template-02, from the repository review in task 663 (candidate T44).

## Propagation

required

## Depends on

- 688

## Evidence

The cited code was read on master at `201bac505` (2026-12-25), and the problem is still there.

- `source/Directory.Build.props:25-29` sets the author, both URLs and the `Unlicense` license outside any template region, so they ship unchanged.
- `msbuild/open-api-document-metadata.props:10-20` copies them into the assembly, and `source/foundation/foundation-server/open-api-document-info.cs:80-81` publishes them as the API's contact and license.
- The version dialog links to the same address through `RepositoryUrl`.
- `.template.config/template.json:234-247` renames the app but leaves repository URLs alone on purpose.
- `unlicense.md` ships as the app's license file.

Read first: `kanban/to-do/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/rr-template-02.md`. Each gives the full reasoning and the counterexamples already ruled out.

## Requirements

- Add template parameters for the repository URL, the project or contact URL, the author and the license.
- Without them, a generated app must not claim this repository's address, author or license. Choose defaults that are clearly the app's own to fill in, and still let a default app build and start.
- The license choice also decides whether `unlicense.md` ships. The file and the property always agree.
- Keep the startup failure in `OpenApiDocumentInfo` when a URL is missing.
- This repository's own packages keep their current metadata.
- `skills/tw-architecture-start` names the parameters and says how to change the values later.

## Checklist

- [ ] Add the parameters and use them in the props file and the license file.
- [ ] Smoke check: no evaluated project property in a generated app names this repository, apart from package references.
- [ ] Smoke check: an app generated with its own values shows them in the API document's contact and license.
- [ ] Update the skill and run `dev lint-skills`.
- [ ] Run `dev template-smoke --matrix`, because template symbols change.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

- It depends on 688 because the license file must be on the lists that start the smoke.
- Existing apps need a manual edit. Say in the results which properties to change.
- The app's starting version number is outside this task.

## Session

- Created: 3445662 (2026-12-25)
