# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: fb1782fa518b639c967e76711b56ca34d4adf33f..6c5a7531a90f2d779a899b540578b38aea67db6f
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: skills/tw-aggregate-pattern/SKILL.md:188

Opportunity (documentation drift; the task says Propagation: required). After this port, the skill's "Which types are modelled" section still puts ProtectedSecret under "These types are not modelled yet" (lines 163-164, bullet at 188). The skill ships in generated apps, so the next agent will think the row is still hand-written. Fix: remove the ProtectedSecret bullet from the not-modelled list. Name it as the first ported plain «Row», with the holder at `platform/postgres/protected-secrets-model.cs` and the partial at `protected-secret-domain.cs`, the same way the Profile, AgentHumanLink and FeedbackItem ports are named at lines 150-151. Add a why: note for task 638-006.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/638-006-port-protected-secret-to-a-ramani-row/work.md

Opportunity (validation record gap). The change alters template output. A type moves from web-infrastructure to web-domain, two new files go under platform/postgres, a new web-domain-tests file is added, and template.json gains an exclude under the (!postgres) condition. AGENTS.md asks for `dev template-smoke` when template output changes, and for `--matrix` when a flag or template-symbol change is involved. The Results and How to validate sections record no template-smoke run. Sibling tasks 638-001 and 638-004 recorded one. Fix: run `./bin/dev template-smoke --matrix`, or at least the default variant plus the postgres-off variant, and record the result under ### How to validate.

## Reviewer summary

Round 1 review of task 638-006 (effort 2, general axis) at 6c5a7531a. I read the diff from fb1782fa5 to HEAD and the implementer's Results and How to validate. I ran no build, test, audit or hooks.

The port is correct. ProtectedSecretsModel (platform/postgres/protected-secrets-model.cs) follows the skill's holder rules: it is internal static, sits in the slice namespace, uses Records(Off) and ApplyProfile<DomainProfile>, and has «Row» with key Name and lengths 128, 256 and 8. The hand-written partial moved to protected-secret-domain.cs so it compiles in web-domain with its generated structure. It keeps Create, Replace and Require, and the null-or-blank checks still run in the same order. The generated configuration keeps the class name, TableName and SchemaName. It adds ValueGeneratedNever on the string key and an explicit PrincipalId conversion. The implementer recorded has-pending-model-changes as clean, and the snapshot agrees.

The member diff was checked and stated:
- The private constructor now takes the six stored attributes, which EF binds by name.
- NameMaxLength, PurposeMaxLength and SuffixMaxLength are new public constants.
- The type has no Version and no base class.

The ef store, the DbContext and ef-principal-store use only Create, Replace, the properties and the DbSet, so no caller breaks. With postgres off, the platform/postgres/** exclude in template.json drops both new source files, and the new test is excluded explicitly. The definition test and the goldens are committed. The Goal restatement repeats the task word for word, so there is no misread.

Two findings are open, both suggestions:
- M1: the tw-aggregate-pattern skill still lists ProtectedSecret as "not modelled yet". This is drift, since the task says propagation is required.
- M2: the record has no template-smoke run, although the change alters template output and a postgres-off template exclusion.

A fix pass is needed.

## Reviewer detail

fix pass needed for open findings M1 M2
