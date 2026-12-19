# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: ad50052f38d1f7895b8cf711f2cb579122160ede..5db6a8dfb6f090bd10b6a899697cb2e071e3995d
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: skills/tw-aggregate-pattern/SKILL.md:197

The shipped skill dropped the sentence saying the remaining types are 'not modelled yet'. It now says 'Task 638-013 covers the remaining identity entity', and the TimeWarp.Identity (`SiteSettings`) bullet looks like the modelled-type bullets around it. A stray blank line also splits that list after the Principal bullet. A reader of 'Which types are modelled' could take SiteSettings as modelled. Fix: say SiteSettings is not modelled yet and remove the blank line. Wontfix: 638-013 ports SiteSettings and rewrites this paragraph, so the ambiguity is short-lived and not worth a fix pass.

## Reviewer summary

Round 1 review of task 638-012 (scope d1f64e531..5db6a8dfb), effort 2, roster general. Credential is now generated from a Ramani model (credentials-model.cs). It is a non-root Entity with StoreOwnedVersion and UseHolderNamespace, copy-on-get Handle and PublicMaterial over HandleField and PublicMaterialField, ReadOnly CredentialType, CreatedAt, Label and RegisteredWith, and derived Fingerprint and IsRevoked. The hand-written partial keeps the 15-parameter private EF constructor (same parameter names). It now forwards to the generated record-taking constructor. The three private Registered* properties are now getters that read RegisteredWith instead of auto-properties. MaxNicknameLength and MaxAccountHintLength are kept. The host configuration (credential-entity-type-configuration-infrastructure.cs) still binds HandleField and PublicMaterialField, the length constants and the three private properties by name, and ignores RegisteredWith and Fingerprint. Create and Snapshot still copy both arrays.

The suppression baseline loses the CA1819 and IDE0052 entries for credential.cs because the pragmas they counted were removed. It is not silencing a check. The generated getter is exempt as auto-generated code, and the IDE0052 target no longer exists. The golden matches the model. The new test calls Definition(), checks that every constructor is private and the EF parameter names, and round-trips Snapshot(7) through InMemoryPrincipalStore. It then updates the copy to version 8 and checks that the stale update is refused. The implementer names the existing store contract tests.

The implementer's record covers every proof the task asks for. It records build 0/0 and 43 targeted test classes, including the PostgreSQL EF store contract. It also records a clean has-pending-model-changes run, apicompat --strict-mode plus an IL compare (constructor accessibility, public members and Version are checked), lint-skills, check-version, template-smoke and the audit. I ran no gates. The only commands were read-only greps of the host mapping, the 638-013 card and the suppression baseline. The implementer restatement matches task.md, so there is no misread.

One nit: the shipped skill text no longer says SiteSettings is not modelled yet. I marked it wontfix because 638-013 rewrites that paragraph. Disposition is accepted-exceptions with 0 open, and it is recorded under ## Results in work.md. Risk: the Registered* properties are now getter-only with no backing field. EF materializes them only through constructor binding. The implementer's PostgreSQL contract run covers that.
