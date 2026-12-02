---
name: tw-csharp
description: >-
  C# coding conventions for indentation, naming (type-stem identifiers; class-scope
  PascalCase / method-scope camelCase; no underscore), file naming (kebab-case with
  Blazor/MSBuild/ASP.NET exceptions and TW0001 enforcement), project/solution
  layout, code organization, coding practices, XML docs, documentation prose,
  and style enforcement. Use when writing or editing .cs files, project layout,
  naming files and folders (including renames and path casing), writing project
  documentation or XML docs, or when prose conflicts with analyzers.
---

# C# Coding Rules

## Project Configuration

- Use Directory.Build.props for shared project properties
- Use Directory.Packages.props for centralized package versioning
- Enable nullable reference types
- Use global-usings.cs for global usings
- Prefer `.slnx` solutions; add projects via `dotnet sln add`, never hand-edit the solution graph
- Target framework: follow repo Directory.Build.props (do not hardcode a TFM such as net9)

## Indentation

- Use 2 spaces (no tabs)
- Use LF line endings

## Bracket Alignment (Allman Style)

When a bracketed construct spans multiple lines, the opening and closing brackets
each go on their own line, aligned with the parent construct.
- Applies to: `{ }`, `< >`, `( )`, `[ ]`
- **Single-line exception:** if the open and close brackets are on the same line,
  leave them inline. Do not split a one-line call or initializer just to satisfy
  Allman. The rule only governs constructs that are *already* multiline.

```csharp
public class Example
{
  private void Method(string param1, string param2)
  {
    // Open and close on the same line: stays inline.
    List<int> small = [1, 2, 3];
    DoSomething(param1, param2);

    // Multiline: each bracket on its own line.
    List<int> numbers =
    [
      1,
      2,
      3
    ];

    if (param1 == "test")
    {
      DoSomething
      (
        param1,
        param2
      );
    }
  }
}
```

## Naming Conventions

### Casing

- **Class scope** (fields, properties, methods, events, constants): PascalCase. No underscore prefix.
- **Method scope** (parameters, locals): camelCase.
- Case is the constructor disambiguator: parameter `httpClient`, field `HttpClient`.

### Type-stem identifiers

For a named type that already names the role, the identifier **is the type name**. Strip a leading `I` from interfaces. Do not invent a second vocabulary.

One instance — exact type name:

```csharp
private readonly OriginHomeDiscovery OriginHomeDiscovery;
private readonly IFileSystem FileSystem;

public void Process(HttpClient httpClient)
{
  HttpClient = httpClient;
}
```

Two instances — qualify the stem; keep the type name as the **head** (English compound). Do not replace it.

```csharp
Person ReceivingPerson;
Person DeliveringPerson;
HttpClient CatalogHttpClient;
HttpClient BillingHttpClient;
IFileSystem LocalFileSystem;
```

```csharp
// ✗ second vocabulary
OriginHomeDiscovery Discovery;
KanbanDependService Depends;
HttpClient CatalogClient;
```

Does **not** apply to primitives and untyped boxes (`string`, `int`, `bool`, `List<T>`, `Dictionary<,>`). Name the meaning (`Title`, `Count`, `PendingTaskIds`). That is not Hungarian (`titleString`).

Rare exception: a type renamed for a global collision (`TimeWarpTerminal`) may drop the vendor prefix on the member (`Terminal`). Do not clip domain words (`OriginHomeDiscovery` → `Discovery`).

`.editorconfig` enforces PascalCase vs camelCase only; it cannot enforce stem matching.

## File and directory naming

**Default:** kebab-case for files, folders, projects, solutions, and docs.
Map filename → type: `user-service.cs` → `UserService`. Types and namespaces stay PascalCase
(language rules above).

**Shape:** lowercase letters and digits; hyphens between words; no leading/trailing/doubled hyphens.
Multi-dot **partial** stems are fine when each segment is kebab: `application-state.close-modal.cs`.

```
✓  global-usings.cs   user-service.cs   features/admin/roles/   how-to-release.md
✗  GlobalUsings.cs     UserService.cs    Features/Admin/Roles/   HowToRelease.md
```

### Explicit exceptions (do not “kebab-force” these)

| Kind | Rule |
|------|------|
| **Blazor** | `.razor` basenames **match the component type** (PascalCase). Matching code-behind / CSS stay paired: `HomePage.razor`, `HomePage.razor.cs`, `HomePage.razor.css`. Do **not** rename to `home-page.razor`. |
| **MSBuild well-known** | `Directory.Build.props`, `Directory.Build.targets`, `Directory.Packages.props`, `BannedSymbols.txt` |
| **ASP.NET host** | `Properties/`, `launchSettings.json`, `appsettings.json`, `appsettings.<Environment>.json` (environment segment is framework-defined) |
| **Blazor host glue** | `_Imports.razor` / `_imports.razor`, `App.razor` where the host template requires those names |
| **Roslyn release notes** | `AnalyzerReleases.Shipped.md`, `AnalyzerReleases.Unshipped.md` |

### Product / template extras (not this skill’s job)

- **Feature cohesive filename grammar** (`name[-function]-layer.cs`, TWA0015/0016): use **`tw-feature-placement`** (architecture). Still kebab; grammar is an additional constraint.
- **Slice isolation / placement**: **`tw-slice-isolation`**.

### Enforcement

- **`.cs` basenames:** `TimeWarp.SourceGenerators` rule **`TW0001`** (`FileNameRuleAnalyzer`). Package family is **`TW*`** — **not** Architecture **`TWA*`**. Configure with `dotnet_diagnostic.TW0001.*` (e.g. severity, `excluded_files`). Default is often off/info; enable per repo as desired. `*.razor.cs` is already on the analyzer’s default exception list.
- Tooling wins over prose (see Enforcement below).
- This skill is the rule for kebab-case file names. No other document is required to apply it.

why: timewarp-flow task 235 (2026-12-02)

## Code organization

- One public type per file (nested types OK)
- Suggested member order: constants → fields → constructors → properties → events → public methods → private methods
- Prefer global usings for shared imports; file-level usings only for rare static usings

## Language Features

### Type Declaration
- Always use explicit types, never use `var`
- ✓ `List<int> list = new();`
- ✓ `Customer customer = await GetCustomer();`
- ✗ `var list = new List<int>();`

### New Operator
- Use target-typed new
- ✓ `HttpClient httpClient = new();`
- ✗ `HttpClient httpClient = new HttpClient();`

### Namespaces
- Use file-scoped namespaces
- ✓ `namespace ExampleNamespace;`
- ✗ `namespace ExampleNamespace { ... }`

### Using Statements
- Prefer global usings in global-usings.cs
- ✓ `global using System;` in global-usings.cs
- ✗ `using System;` at top of each file

### C# 15 and .NET 11

C# 15 feature notes are outside this skill. Style for those features stays the style in this skill.

why: timewarp-flow task 235 (2026-12-02)

## Coding practices

- Prefer `required` / constructor validation over fake defaults on non-nullable properties that must be validated; use `null!` only when the member is definitely assigned before use (e.g. framework-set)
- Async methods: `Async` suffix; no sync-over-async (`.Wait()` / `.Result`)
- Prefer specific exceptions; use `ArgumentNullException.ThrowIfNull` and `ArgumentException.ThrowIfNullOrEmpty`

## XML documentation

Public surface only:

- Present tense; no temporal language (same ban as Code Comments)
- `summary` / `exception` when throwing; use `see cref` sparingly
- Do not require XML on every private member

## Documentation prose

- Temporal language ban: see Code Comments (applies to docs too)
- Fenced code blocks always declare a language
- Single H1 per markdown document

## Code Comments

- NEVER use temporal comments like "currently", "now", "at this time"
- Reference specific versions if needed: "As of version X.Y.Z..."
- Focus on what the code does, not when it was written

## Enforcement (L2 pointer)

- Style truth: `.editorconfig`, Directory.Build.props, analyzers, CI
- If prose conflicts with the build, follow L2 (tooling wins)
- Suppressions need justification
- Do not embed Roslynator (or other) rule catalogs in skills

## Refactor safety

- Create and verify replacements before deleting originals

## Agent Context Regions

Non-trivial source files carry `#region Purpose` / `#region Design` (/ `#region Open Questions`)
blocks; keep them reconciled with every edit. See the `tw-agent-context-regions` skill for formats,
the maintenance rule, and the Q&A lifecycle.
