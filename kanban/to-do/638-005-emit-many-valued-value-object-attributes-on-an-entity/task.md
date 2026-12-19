# Emit many-valued value-object attributes on an entity

## Parent

638

## Description

`SiteSettings.EntraAcceptedTenants` is `IReadOnlyList<EntraAcceptedTenant>`, stored by the host
mapping as jsonb with a converter and comparer. The reader refuses a many-valued attribute whose
element is not `string` (TWE021). `Credential.RegisteredWith` is a single-valued record the host
mapping ignores and stores as private scalar fields; check whether the reader accepts that
attribute today and add support here if it does not.

The library types are non-root «Entity» classes with no generated EF configuration, so this task
is about the domain structure. A generated configuration for such a list is out of scope unless
a «Row» or root needs it.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.

Propagation: required

## Requirements

- A many-valued attribute whose element is a hand-written record or a model «ValueObject» emits
  `IReadOnlyList<T>` with the setter visibility the class's other attributes use. TWE021 still
  refuses it on a class whose configuration the generator writes, unless this task adds that
  mapping too.
- Record the answer for a single-valued attribute of a hand-written record type
  (`RegisteredWith`): accepted as is, or added here.
- Tests assert the generated property for the list and for the single-valued record, and TWE021
  where it still applies.
- Update "Refused vs. not expressible" in `skills/tw-aggregate-pattern`. Run `dev lint-skills`.
- Generators live in `source/analyzers/timewarp-architecture-analyzers/generators/`. The profile is `source/container-apps/web/platform/domain-model/domain-profile-model.cs`; `timewarp-identity` compiles a copy of it (`CompileDomainProfile` in `timewarp-identity.csproj`), so the profile file stays the one source.

## Checklist

- [ ] Many-valued non-string attribute emitted on an «Entity»
- [ ] Single-valued record attribute checked or added
- [ ] Analyzer tests
- [ ] Skill updated; `dev lint-skills`

## Session

- Created: implement walk on 638 (2026-12-19)

## Notes

- Parent 638. No `## Depends on`. 638-012 and 638-013 wait on this id.
