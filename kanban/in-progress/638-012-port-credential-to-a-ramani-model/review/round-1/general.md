# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: ad50052f38d1f7895b8cf711f2cb579122160ede..5db6a8dfb6f090bd10b6a899697cb2e071e3995d
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: skills/tw-aggregate-pattern/SKILL.md:197

The shipped skill dropped the sentence saying the remaining types are 'not modelled yet'. It now says 'Task 638-013 covers the remaining identity entity', and the TimeWarp.Identity (`SiteSettings`) bullet looks like the modelled-type bullets around it. A stray blank line also splits that list after the Principal bullet. A reader of 'Which types are modelled' could take SiteSettings as modelled. Fix: say SiteSettings is not modelled yet and remove the blank line. Wontfix: 638-013 ports SiteSettings and rewrites this paragraph, so the ambiguity is short-lived and not worth a fix pass.

## Reviewer notes

I reviewed the Ramani model, the golden, the hand-written partial, the host EF configuration it must still satisfy, the suppression-baseline change, the new Definition/constructor/Version test, the skill edit and the implementer's recorded gates. Correctness: the public surface is unchanged. The private EF constructor keeps the 15 parameter names, and so do HandleField, PublicMaterialField, the length constants and the private Registered* properties the host maps by name. Copy-on-get uses [..], which copies like ToArray. Create and Snapshot still copy the arrays. Version passes from the trailing parameter to base(id, version). Nothing is silenced or weakened: the baseline removal reflects removed pragmas, and no test or expected value was loosened. The Design region is reconciled with the model. Every task requirement has a recorded proof: has-pending-model-changes, apicompat plus IL compare, store contract tests on both stores and the golden. The only finding is one nit in the skill wording, marked wontfix because 638-013 rewrites that paragraph.
