# Render Ramani class models in TimeWarp DevTools

## Description

Make DevTools Diagrams show the actual Ramani class models already defined in the architecture template. Task 648 shipped Diagrams with only Muundo's Observed packages because a trial of the Ramani reader could not resolve the app's domain profile and stereotypes. Render models from their C# definitions in the existing catalog.

## Checklist

- [x] Reproduce and diagnose Ramani's model-reader failure against the real solution, including project and metadata reference resolution as applicable. Fix the cause without suppressing reader diagnostics, using pre-generated SVGs, or changing valid domain semantics to hide the error.
- [x] Register a compatible Ramani DevTools provider alongside Muundo. Keep Observed packages, State, Repo Explorer and About functional and preserve the existing development-only Aspire and template-feature behavior.
- [x] Verify the actual development catalog includes and renders all real Ramani class-model definitions in the solution, including Roles, Agent Human Links, Profiles, Ledger and identity credentials. Ensure navigation and first selection are usable and verify source-backed rendering in a generated web app.
- [x] Add focused regression coverage for the real model reader and catalog/rendering failure. Run the changed tests and repo build and template-smoke gates. Record the observed model inventory and visual evidence.

## Session

- Created: 01a29d03-a75a-73a3-a16f-0388dc056867 (2026-12-22)

## Notes

The earlier run displayed `CM010: Class model: ApplyProfile needs one type argument that derives TimeWarp.Ramani.Classes.Profile` and `CM015: Class model: 'DomainModel.DomainProfile.AggregateRoot' is not a record that derives TimeWarp.Ramani.Classes.Stereotype`. In `source/container-apps/web/platform/domain-model/domain-profile-model.cs`, DomainProfile derives Profile, and AggregateRoot derives Entity, which derives Stereotype. The trial hit these diagnostics in `source/container-apps/web/features/agent-links/agent-human-links-model.cs`. See task 648 Results and the current DevTools host program. If resolution needs a change in Ramani or DevTools, identify the owning repo and establish the dependency through its own task and published package.
