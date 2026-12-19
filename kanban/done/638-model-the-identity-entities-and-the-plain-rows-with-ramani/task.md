# Model the identity entities and the plain rows with Ramani

## Description

Steven (2026-12-18): the goal is to model **every** entity with Ramani and generate its structure,
not only the ones task 636's ballot chose. 636 resolved to port Profile, AgentHumanLink,
FeedbackItem and FeedbackAttachment (636-001 to 636-006), and to keep the rest hand-written:
`Principal`, `Credential` and `SiteSettings` in `timewarp-identity`, and the nine plain rows
(`PrincipalRoleAssignment`, `PrincipalAgentScopeGrant`, `ProfileAvatar`,
`FeedbackAttachmentBytes`, `CreditBalance`, `CreditDebit`, `CreditReceipt`,
`ConsumedPaymentReference`, `ProtectedSecret`). Steven's direction overrides that as an end state.
"Hand-written" is where they are now, not a rule.

The library being a separate package is not a reason to keep it hand-written. Making the domain
profile and generators usable from `timewarp-identity` is part of the work.

This card is in backlog until the 636 children have merged. Then Steven reviews how those ports
went and the scope here is settled.

## Requirements

1. **Identity library.** Make the domain profile and generators available to `timewarp-identity`
   (for example, move the profile into a shared package the library and the web app both use).
   Record the effect on the library's package consumers.
2. **Generator gaps.** List what each remaining type needs that the generators don't emit yet
   (copy-on-get byte arrays, multi-valued attributes, the store-owned `Version`, and anything else
   found). Each gap becomes a generator child task, ordered before the ports that need it.
3. **Plain rows.** Decide for each of the nine whether it becomes an entity inside an aggregate or
   a modelled row of its own. None stays outside the model by default.
4. Break the work into child tasks with `## Depends on`, like 636.

## Depends on

- 639

## Checklist

- [x] 636 children merged; Steven's review of how the ports went recorded here
- [x] Domain profile and generators usable from `timewarp-identity`
- [x] Generator gaps listed and filed as children
- [x] Each plain row's placement decided
- [x] Port children filed with dependencies

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-18), from Steven after the 636 ballot: "we're going to model all of these things"; the identity package "isn't such a big deal".
- Updated (2026-12-18), Steven: the rewording moved to its own card, 639, right after 636.
- 2026-12-19: Steven reviewed the outcome of the 636 ports with Codex and identified 638 as the next task. Codex reported that the ports and generator extensions merged, FeedbackAttachment proved the model can coexist with hand-written EF mapping, and all eight template smoke variants passed after the fixes. Steven then explicitly directed Codex to “launch it.” Proceed with 638 as written. All three identity types and all nine plain rows are in scope. Decide placement from current ownership and order each generator gap before the ports that depend on it.
