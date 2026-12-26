# Remove the Muundo workarounds

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- TimeWarpEngineering/timewarp-muundo#025
- TimeWarpEngineering/timewarp-muundo#033
- TimeWarpEngineering/timewarp-muundo#034

This waits for the next release of `TimeWarp.Muundo` with the tasks above in it. Steven decides about releases.

## Checklist

- [ ] **RR-roslyn-01:** A consumer of the package needs three hand-added references; the in-process MSBuild setup is obsolete.
- [ ] **RR-conformance-02:** Unclaimed names carry no kind, so a project missing from the model cannot fail the check.
- [ ] **RR-conformance-04:** Every check compiles the whole solution, even with no namespace rule.
- [ ] **RR-conformance-06:** Known out-of-solution projects cannot be excluded, so the unlisted-project error stays off.

## What to do

- Both repositories: delete the three extra package references.
- `timewarp-architecture`: use the project-level check. Then delete the second solution read with its loop, the
  `Configuration` environment variable, and list the five projects its solution leaves out on purpose.

## Findings

### RR-roslyn-01

- **Where:** `source/timewarp-muundo-roslyn/timewarp-muundo-roslyn.csproj:19-23`;
  `source/timewarp-muundo-roslyn/msbuild-registration.cs:11-18`;
  `source/timewarp-muundo-roslyn/namespace-reader.cs:53` and `:239-241`
- **Fix:** delete `msbuild-registration.cs`, its call, the locator reference, and the two compile-only
  references.

### RR-conformance-02

- **Where:** `source/timewarp-muundo-conformance/unclaimed-name-finding.cs:10-40`;
  `source/timewarp-muundo-conformance/conformance-check-options.cs:16`;
  `source/timewarp-muundo-conformance/solution-conformance.cs:89-107` and `:198-210`
- **Fix:** put a closed kind on the finding (project, namespace, package) and let the option name the kinds that
  are errors. Make an unclaimed project an error by default. Key the "seen" set by name and kind, because a project
  and a namespace often share a name. The consumer can then delete its loop.

### RR-conformance-04

- **Where:** `source/timewarp-muundo-conformance/solution-conformance.cs:63`
- **Fix:** let the caller ask for a project-level check, which skips `NamespaceReader`. It has to be explicit: a
  bound name may be an assembly or a namespace (`assembly-names.cs:5`), so the model cannot say that it has no
  namespace rule. A project-level check does not see compile failures, and the option's comment should say so.

### RR-conformance-06

- **Where:** `source/timewarp-muundo-conformance/conformance-check-options.cs:18-23`;
  `source/timewarp-muundo-conformance/solution-conformance.cs:109-112`
- **Fix:** replace the bool with the list of paths the caller accepts as unlisted, relative to the solution
  directory. Anything else unlisted is an error. An accepted path that matches nothing should be an error too, so
  the list cannot go stale.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 720d86197.
- Change only what this card names. Stop before a release.
- timewarp-jenzi needs the same change. File a task there when this one is done.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T16 of the repository review in TimeWarpEngineering/timewarp-muundo#020. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
