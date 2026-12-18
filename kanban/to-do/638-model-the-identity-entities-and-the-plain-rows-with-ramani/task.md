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

1. **Wording, first.** 636's fold-in states the hand-written set as a permanent rule:
   `skills/tw-aggregate-pattern` "Which types are modelled", and the Design regions of
   `principal.cs`, `credential.cs` and `site-settings.cs` ("deliberately NOT", "stay
   hand-written"). Reword each to "not modelled yet", name the gap that blocks it (generator
   facet, package reference, or a shape such as copy-on-get byte arrays), and link this task.
2. **Identity library.** Make the domain profile and generators available to `timewarp-identity`
   (for example, move the profile into a shared package the library and the web app both use).
   Record the effect on the library's package consumers.
3. **Generator gaps.** List what each remaining type needs that the generators don't emit yet
   (copy-on-get byte arrays, multi-valued attributes, the store-owned `Version`, and anything else
   found). Each gap becomes a generator child task, ordered before the ports that need it.
4. **Plain rows.** Decide for each of the nine whether it becomes an entity inside an aggregate or
   a modelled row of its own. None stays outside the model by default.
5. Break the work into child tasks with `## Depends on`, like 636.

## Checklist

- [ ] 636 children merged; Steven's review of how the ports went recorded here
- [ ] Skill and Design-region wording changed from "stays hand-written" to "not modelled yet", with the blocking gap
- [ ] Domain profile and generators usable from `timewarp-identity`
- [ ] Generator gaps listed and filed as children
- [ ] Each plain row's placement decided
- [ ] Port children filed with dependencies

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-18), from Steven after the 636 ballot: "we're going to model all of these things"; the identity package "isn't such a big deal".
