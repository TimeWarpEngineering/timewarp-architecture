# Remove the unused heroicons package

## Description

The web app references `timewarp-heroicons` and uses no icon from it. The icons on the pages come from Fluent UI or are drawn in the page. Remove the package, so that new apps made from this template do not get it either.

## Evidence

Read on 2026-12-26. A search for `heroicon` and `hero-icon` outside `kanban/` finds only these two lines:

- `Directory.Packages.props:281`, the version
- `source/container-apps/web/projects/web-spa/web-spa.csproj:93`, the reference

## Checklist

- [ ] Search again for a component from `TimeWarp.HeroIcons`, also in files that the template generates.
- [ ] Delete the reference in `web-spa.csproj` and the version in `Directory.Packages.props`.
- [ ] Build, run the tests and the template smoke test.
- [ ] Open the app and check that the icons in the menu, the header and the dialogs still show.

## Constraints

- Change nothing else about the icons.
- `crunchit` and `timewarp-dev-tools-app` have the same unused reference, copied from this template. They get this change through their normal upstream sync, not in this task.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked for this task on 2026-12-26, while deciding on the repository review in TimeWarpEngineering/timewarp-heroicons#027.
