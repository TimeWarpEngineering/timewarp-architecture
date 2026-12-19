# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: fb1782fa518b639c967e76711b56ca34d4adf33f..6c5a7531a90f2d779a899b540578b38aea67db6f
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: skills/tw-aggregate-pattern/SKILL.md:188

Opportunity (documentation drift; the task says Propagation: required). After this port, the skill's "Which types are modelled" section still puts ProtectedSecret under "These types are not modelled yet" (lines 163-164, bullet at 188). The skill ships in generated apps, so the next agent will think the row is still hand-written. Fix: remove the ProtectedSecret bullet from the not-modelled list. Name it as the first ported plain «Row», with the holder at `platform/postgres/protected-secrets-model.cs` and the partial at `protected-secret-domain.cs`, the same way the Profile, AgentHumanLink and FeedbackItem ports are named at lines 150-151. Add a why: note for task 638-006.

### M2 — Severity: suggestion — Status: open

- Location: kanban/in-progress/638-006-port-protected-secret-to-a-ramani-row/work.md

Opportunity (validation record gap). The change alters template output. A type moves from web-infrastructure to web-domain, two new files go under platform/postgres, a new web-domain-tests file is added, and template.json gains an exclude under the (!postgres) condition. AGENTS.md asks for `dev template-smoke` when template output changes, and for `--matrix` when a flag or template-symbol change is involved. The Results and How to validate sections record no template-smoke run. Sibling tasks 638-001 and 638-004 recorded one. Fix: run `./bin/dev template-smoke --matrix`, or at least the default variant plus the postgres-off variant, and record the result under ### How to validate.

## Reviewer notes

Reviewed the full product diff (template.json, the two goldens, protected-secrets-model.cs, protected-secret-domain.cs, the two deleted hand-written files, and the new definition test) against task.md, the Goal restatement, and the «Row» and Model-sourced aggregate rules in skills/tw-aggregate-pattern.

Checks that pass:
- Holder shape and namespace.
- Key Name, lengths 128, 256 and 8, and unbounded ciphertext.
- TableName and SchemaName are kept.
- The constructor binds by parameter name.
- Create, Replace and the private checks keep their behavior.
- Callers (EfProtectedSecretStore, EfPrincipalStore, the PostgresDbContext DbSet) need no change.
- Postgres-off template exclusion covers the new source files and the test.
- The model snapshot matches the generated mapping, and has-pending-model-changes is recorded clean.
- The implementer stated which of constructor accessibility, public members and Version handling the port checked.
- The Design regions were reconciled. Intent from the deleted files is kept between the model Design region, the partial and the PostgresDbContext Design region.

No Violations. Two Opportunities are open: M1, skill drift in tw-aggregate-pattern; M2, no template-smoke result recorded for a change to template output.
