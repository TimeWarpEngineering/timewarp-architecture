# Generated apps get their own UserSecretsId values

## Description

`dotnet new timewarp-architecture` copies the template's own `UserSecretsId` values into every
generated app. An instance on a machine that also runs the template, or another instance, reads
and writes the same secret stores.

Found on 2026-12-16 while regenerating crunchit from `v2.0.0-beta.41` (crunchit task 060) on
twe-002, where the template runs as `arch.timewarp.work`. The generated web-server and AppHost had
the template's ids:

- web-server: `0e53fdd3-6f93-4d5a-9c86-040621f7929e`
- aspire-app-host: `a3d4de92-958f-4e04-b927-9d7605bee60e`

A `dev run` of that instance would have used the template's Entra client and secret and its
`Authentication:Entra:PublicOrigin`, its payment settings and `Mpp:ChallengeSecret`, its
`Parameters:postgres-password`, its Neon connection strings and its Azure subscription and
resource group. Setting `WebAuthnOptions:AllowedRpIds:0` for the instance would have replaced
`arch.timewarp.work` and broken passkeys on the template instance. `dev deploy` copies user
secrets into the deploy environment, so the instance could also have deployed against the
template's Neon database and resource group.

`.template.config/template.json` has no `guids` section today. `dotnet new` replaces each GUID
listed there with a new one per generation, in every file and in every format.

## Requirements

- Every `UserSecretsId` in a generated app is a GUID made at generation, different from the
  template's and different between two generations.
- Any other place that names one of those ids literally follows the same replacement (the dev CLI
  AI preflight and the agent-chat files mention `UserSecretsId`; check whether they carry a literal).
- The template repo's own ids do not change, so existing secret stores on developer machines keep
  working.
- A test generates the app and fails when a generated `UserSecretsId` equals the template's.

## Checklist

- [x] List every `UserSecretsId` and every literal use of those GUIDs in the tree.
- [x] Add them to `guids` in `template.json`, or the equivalent generated symbol.
- [x] Add the generation test.
- [ ] `dev build`, `dev test`, and the template smoke.
- [x] Say in the instance upgrade notes that an instance generated before this fix sets its own
      ids by hand (crunchit task 063).

## Propagation

template-only

## Session

- Created: 10f52d17-9de4-4734-8cdd-39d4e45081e1 (2026-12-16), filed from a crunchit session

## Notes

- The same generation step also repeats the template's fixed local ports (ingress `63610`/`63620`,
  web-server `63611`/`63621`, dashboard `17304`/`15217`), so two instances on one machine collide.
  Only `ingress-port` is randomised. That is a separate change; crunchit 060 moves its ports by hand.
