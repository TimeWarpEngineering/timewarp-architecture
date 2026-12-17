# Update Aspire to 17.0.2

## Description

Aspire 17.0.2 is out. Steven already updated the Aspire CLI to 17.0.2 (`aspire update --self`),
and `AGENTS.md` requires the CLI to match `<AspireVersion>` in `Directory.Packages.props`, which is
still 17.0.1. Run `aspire update` (or edit the pins to the same result) so the repo matches the CLI.

Checked 2026-12-17:

- `<AspireVersion>17.0.1</AspireVersion>` in root `Directory.Packages.props`; every Aspire package
  reads it.
- `Aspire.Hosting.EntityFrameworkCore` keeps its own preview suffix after the property:
  `$(AspireVersion)-preview.1.26602.2` today. The 17.0.2 build on nuget.org is
  `17.0.2-preview.1.26615.6`.
- `ingress-resource.cs` Design region names "17.0.1 DcpExecutor.TryGetEffectiveFixedPublicPort"
  for the randomized-ports behaviour (task 582). Confirm it still holds on 17.0.2 and update the
  version in that note.

## Requirements

- `<AspireVersion>` is 17.0.2 and the EF preview suffix is the 17.0.2 build.
- Anything else `aspire update` changes is reviewed and kept only if needed; record what it
  changed in Results.
- The 17.0.1 references in Design regions are checked against 17.0.2 and updated.
- Generated apps carry these pins: `dev template-smoke --matrix` passes.

## Checklist

- [x] `aspire update`; pins at 17.0.2 (EF preview suffix included)
- [x] 17.0.1 Design-region references checked and updated
- [x] `dev build` 0/0
- [x] aspire-tests pass
- [x] `dev template-smoke --matrix`
- [x] `ganda repo audit`

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-17), from Steven: Aspire 17.0.2 is out and the CLI is already updated.
