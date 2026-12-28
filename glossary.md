# Glossary

Shared meanings for words this repository uses.

When an agent or reviewer has to ask what a term or acronym means, or sees one used two ways, the definition goes into `glossary.md` in the same PR.

## Terms

| Term | Meaning |
|------|---------|
| deployment chat target | The Ask chat target set by the deployment's configuration: `AI:Endpoint`, `AI:Model`, and `AI:ApiKey` (`AI__Endpoint`, `AI__Model`, `AI__ApiKey` as environment variables), set together with no defaults. When set it overrides the site (Admin → AI) and personal (Profile) targets. Code calls it the host chat target (`HostChatTarget`, `ManagedByHost`, `SupersededByHost`); user-facing copy says deployment chat target. |
| locked account | An account with access suspended. The identity library calls this state `IsQuarantined`. Unlocking restores access. |

## Acronyms

| Acronym | Expansion |
|---------|-----------|
| _example_ | Replace this row with a repo-specific short form and what it expands to. This example row is not a glossary entry. |
