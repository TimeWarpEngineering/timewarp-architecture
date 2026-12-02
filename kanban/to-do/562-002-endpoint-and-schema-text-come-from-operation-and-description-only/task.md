# Endpoint and schema text come from [Operation] and [Description] only

## Description

### Summary

OpenAPI summaries and descriptions stop reading XML doc comments. Operation text comes from
`[Operation]`. Contract property text comes from `[Description]`.

### Why

> Decision, Steven 2026-12-02: in C#, a comment is allowed only inside a file's Purpose,
> Design or Open Questions region. The rule is absolute. `///` XML doc comments are not an
> exception, in packed libraries or anywhere else. Text that a tool consumes (OpenAPI, CLI
> help, MCP tool lists) lives in an attribute, so there is one source of truth. Steven:
> "We don't want two sources of truth, we only want one." "yes make it absolute".
> The reader we optimize for is an agent that has the source. Purpose and Design say what a
> file is for and why it is the way it is. A comment beside a line is checked by nothing and
> can only match the code or be wrong.


Today the summary has three sources, first non-empty wins: `[Operation(Description = ...)]`,
`///` on the request, `///` on the outer `[ApiEndpoint]` class. The description comes only from
`///`. Property text comes from `///` through `open-api-member-documentation.cs`, which reads
the assembly's `.xml` file. The generator also takes each contract assembly's `.xml` as an
AdditionalFile, because the compiler does not attach XML docs to referenced assemblies on a
command-line build.

### What

- Bump the `TimeWarp.Contracts` pin to the version that has the long-description property
  (timewarp-contracts task 015).
- **Generator.** `fast-endpoint-emitter.cs`, `fast-endpoint-source-generator.cs`,
  `endpoint-documentation-resolver.cs`, `contract-documentation.cs`: summary is
  `[Operation].Description`, description is the new property. Remove both XML fallbacks, the
  AdditionalFile `.xml` pass and the host wiring that supplies it. The generated class no
  longer gets a `///` block.
- **Properties.** Schema and parameter descriptions come from
  `System.ComponentModel.DescriptionAttribute` on the property, with the same fallback to the
  same-named property on an implemented `I*Details` interface that
  `open-api-member-documentation.cs` has today. Remove the XML reader. Check whether
  FastEndpoints.OpenApi still copies a `///` summary onto a schema by itself; if it does, turn
  that off or state in Design why it cannot produce a second source.
- **Move the text.** For every contract, move the request and outer-class `///` text into
  `[Operation]`, and property `///` text into `[Description]`. Compare the OpenAPI document
  before and after: operation summaries, descriptions and property descriptions are unchanged
  except where two sources disagreed, and each such case is listed in the task notes.
- **Analyzer.** TWA0035 suggests `[Operation]`. Add or extend a diagnostic so a routed
  contract with no `[Operation(Description = ...)]` is reported, since there is no XML
  fallback any more. Take the next free id from the header if a new id is needed.
- **Skill.** Update `skills/tw-web-api-contracts` to say where operation and property text
  goes. Run `dev lint-skills`.
- Removing the `///` lines themselves from contract files belongs here for the lines that were
  moved, so the text never exists in two places.

### Waits on (other repos)

- timewarp-contracts task 015, released, so the pin can move

## Checklist

- [ ] Summary and description come only from `[Operation]`
- [ ] Property descriptions come only from `[Description]`, with the interface fallback
- [ ] The XML reader, both XML fallbacks and the AdditionalFile pass are gone
- [ ] Every contract's text is moved, and the before/after OpenAPI comparison is in the notes
- [ ] A routed contract with no operation description is a diagnostic
- [ ] `tw-web-api-contracts` states the rule; `dev lint-skills` passes
- [ ] `dev build` 0 warnings; `dev template-smoke` passes

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-02)
