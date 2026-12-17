# Generated app builds with api off and grpc on

## Description

The template-smoke variant SmokeNoApi (`--api false`, grpc on) does not build. Reported by the
task 628 walk (2026-12-17) from `./bin/dev template-smoke --matrix`:

`source/container-apps/aspire/projects/aspire-app-host/ingress-resource.cs(345)`: CS0103, the name
`appHostProjects` does not exist in the current context.

What is known:

- Task 623 (PR #828, commit `d12123816`) is the last change to that file. It put the
  `appHostProjects` parameter of `ConfigureRoutes` and its call site under `#if api || grpc`, with
  an `#else` form that has no parameter. The grpc route inside `ConfigureRoutes` (`#if grpc`) uses
  `appHostProjects.GrpcServerResourceBuilder`.
- Read as C#, those regions are consistent: with grpc on, `api || grpc` is true and the parameter
  exists. The error says the generated file has the parameterless form and the grpc route together.

What is not known: why. The cause has not been found. One possibility is how the template engine
evaluates `#if api || grpc` (no parentheses) during generation, but that is untested. An attempt to
generate this variant locally from the master checkout failed (`dotnet new` exit 100) before
writing the file, so the generated output was not inspected.

Task 623 added the both-off combination to template smoke. This combination (api off, grpc on) is
in the nightly `--matrix` run only, so PR CI did not catch it.

## Requirements

- Generate the SmokeNoApi variant, read the generated `ingress-resource.cs`, and record the actual
  cause in Results before changing code.
- `./bin/dev template-smoke --variant SmokeNoApi` builds, with no suppression added.
- Every other variant still builds: `./bin/dev template-smoke --matrix`.
- If the cause is how the template engine reads a directive form, check the rest of the template
  for the same form and fix or list each one.

## Checklist

- [ ] Reproduce SmokeNoApi and inspect the generated `ingress-resource.cs`.
- [ ] Record the cause.
- [ ] Fix it.
- [ ] Search for the same pattern elsewhere in the template.
- [ ] `./bin/dev build` and `./bin/dev template-smoke --matrix`.

## Propagation

required

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-17), from the task 628 walk's Notes.

## Notes

- Source of the report: `kanban/done/628-generated-app-tests-read-template-repo-values-that-generation-rewrites/work.md`, Notes.
