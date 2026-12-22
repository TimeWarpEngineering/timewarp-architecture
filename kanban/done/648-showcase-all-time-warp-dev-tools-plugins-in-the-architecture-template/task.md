# Showcase all TimeWarp DevTools plugins in the architecture template

## Description

Make the architecture template showcase the complete released TimeWarp DevTools plugin suite in its existing Aspire-launched development host. The installed DevTools 1.0.0-beta.8 package set includes State, Repo Explorer, and Diagrams. The shell supplies About. Verify the plugin inventory against the matching upstream release.

## Checklist

- [x] Register Repo Explorer and Diagrams alongside the existing State plugin, with compatible central package pins and the built-in About page intact.
- [x] Supply a usable repository root for Repo Explorer and Diagrams during the normal Aspire development launch in both this repo and generated apps. Honor supported configuration overrides and avoid inferring the repository from arbitrary enclosing directories.
- [x] Preserve State telemetry and the run-mode-only DevTools resource. Keep DevTools out of publish and preserve template feature flags, including web-off generation.
- [x] Show users how to open DevTools from Aspire and what the bundled plugins do in the relevant existing docs.
- [x] Verify a normal development launch exposes the plugin inventory and that State, Repo Explorer, and Diagrams open and use the intended data. Run the repo build and template smoke gates, including the flag matrix if template symbols change.

## Session

- Created: 01a29d03-a75a-73a3-a16f-0388dc056867 (2026-12-22)

## Notes

Start at `source/container-apps/web/projects/dev-tools-host/` and `source/container-apps/aspire/projects/aspire-app-host/web-server-resource.cs`. Repo Explorer and Diagrams expose `AddRepoExplorer()` and `AddDiagrams()`. The no-argument registrations support `RepoExplorer:RepositoryRoot` and `Diagrams:RepositoryRoot`; Diagrams falls back to the Repo Explorer setting.
