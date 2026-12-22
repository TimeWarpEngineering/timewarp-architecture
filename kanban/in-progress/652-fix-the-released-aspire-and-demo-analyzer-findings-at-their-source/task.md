# Fix the released Aspire and demo analyzer findings at their source

## Description

A generated beta.44 instance under the Ganda factory style reported nine non-CS1591 diagnostics in Aspire service defaults, the superhero DTO, and weather route formatting.

## Propagation

required

## Checklist

- [x] Resolve the five CA1062 findings in Aspire Extensions and LogRedactionExtensions using appropriate argument guards or narrower verified APIs. Address CA1724 with a specific type name and preserve consumers.
- [x] Format the optional Days query parameter using invariant culture and use explicit NameValueCollection typing for IDE0008. Verify null and representative values under different cultures.
- [x] Resolve CA1002 on the superhero response with DTO serialization and client/server interoperability checks. Preserve its wire shape and applicable callers.
- [x] Verify the relevant tests, dev build, and generated app smoke. Narrow only exemptions made unnecessary by these changes.

## Session

- Created: 01a29d80-08d3-7292-b175-c43a4f8573ff (2026-12-22)

## Notes

The published test runfile guards do not apply to the weather contract. Task 562-001 and the Foundation generator are outside this card.
