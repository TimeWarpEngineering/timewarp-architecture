# Generated app tests read template-repo values that generation rewrites

## Description

Two web-server integration tests fail in every generated app and pass in the template repo. They
are not flaky. They compare against values that `dotnet new` rewrites during generation.

**`Agent_Skill_Digests_Should_Match_The_Served_Bytes`**
(`tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs`). Root cause,
verified:

- `source/container-apps/web/projects/web-spa/wwwroot/.well-known/agent-skills/index.json` is a
  checked-in file with literal `sha256:` digests of the two `SKILL.md` files beside it.
- Both `SKILL.md` files contain `TimeWarp.Architecture` (the template `sourceName`):
  `timewarp-identity/SKILL.md` line 3, `host-discovery/SKILL.md` lines 3 and 6. Generation replaces
  it with the app name, so the served bytes change and the literal digests do not.
- Checked 2026-12-17: `dotnet new timewarp-architecture -n Contoso.Shop` (installed template
  2.0.0-beta.41) writes `timewarp-identity/SKILL.md` with sha256 `8f1b625e…` and
  `host-discovery/SKILL.md` with `eeaf557f…`; `index.json` still says `57b17b14…` and `3286cdc8…`.
  In the template repo the files hash to the index values.
- The test loops over the skills and throws on the first one, `timewarp-identity`, so the
  `host-discovery` mismatch is never reported.

**`Description_Attribute_Should_Reach_The_Document`**
(`tests/container-apps/web/web-server-integration-tests/open-api-typed-id-tests.cs:99`). Root cause,
verified from the log: the test reads the OpenAPI schema key
`TimeWarpArchitectureFeaturesAdminRolesGetRoles_Response`. In a generated app the namespace is the
app's, so the key is different and `GetProperty` throws `KeyNotFoundException`.

**Why it looked intermittent.** Push and PR runs smoke only `SmokeDefault` and build its test
projects without running them (run 49954337829: `Variants: SmokeDefault`). The nightly run passes
`--matrix` and runs the generated-app test projects (run 49865571764: `generated-app test projects
included`). There both tests failed in all 6 variants that have web on (6 of 6 each). They are
steady failures that only the nightly run executes.

## Requirements

- The served agent skills are generated from code, not hand-written static files. The two
  `SKILL.md` files and `index.json` under
  `source/container-apps/web/projects/web-spa/wwwroot/.well-known/agent-skills/` stop being
  committed content:
  - The protocol text that is the same on every host (algorithm ES256, SPKI DER key format, DER
    signatures, key id rule, the `TimeWarp.Identity.AgentKey.Register.v1:` and `.Token.v1:`
    signed-data prefixes, `AgentKeyProof.BuildSignedData`, the two clients) ships in the
    TimeWarp.Identity package (`source/libraries/timewarp-identity`), written once.
  - The host facts come from the app: the ceremony route table from the identity contracts'
    `[ApiRoute]`s under `source/container-apps/web/features/identity/`, the scopes the app
    defines (including app-only ones such as `demo:invoke`), the host name, and the links to
    `/auth.md` and `/llms.txt`. `host-discovery` is built from the app's discovery surfaces the
    same way (`AgentDiscoveryLinks` and the catalogs in `platform/agent-discovery/`).
  - The same URLs keep working: `/.well-known/agent-skills/index.json`,
    `/.well-known/agent-skills/timewarp-identity/SKILL.md`,
    `/.well-known/agent-skills/host-discovery/SKILL.md`, with today's media types.
  - Built at build time or at serve time: pick one and record why in the Design region of the
    owning file.
- Each `index.json` digest is the sha256 of the exact bytes served at its `url`, computed from those
  bytes, in the template repo and in every generated app. No literal digest is committed.
- A test fails when a route, scope, or discovery surface named in a served skill does not exist in
  the app, so the skill cannot drift from the code.
- The digest test checks every skill and reports each mismatched URL, not only the first.
- `Description_Attribute_Should_Reach_The_Document` finds the schema key from the type the app
  actually has (for example from `typeof(...).FullName` or by locating the schema), not a literal
  containing the template namespace.
- Search the generated-app test projects for other literals that generation rewrites
  (`TimeWarp.Architecture`, `TimeWarpArchitecture`, `timewarp-architecture`, the template
  `UserSecretsId`s) and fix any that a test compares against.
- Proof: both tests pass in a generated app with a name other than the template's.

## Checklist

- [ ] Move the shared protocol text into TimeWarp.Identity.
- [ ] Build both served skills and `index.json` from code (routes, scopes, discovery surfaces); remove the static files.
- [ ] Digests computed from the served bytes; none committed.
- [ ] Drift test: every route, scope, and surface a skill names exists in the app.
- [ ] Digest test reports every mismatched skill.
- [ ] OpenAPI typed-id test derives the schema key.
- [ ] Search generated-app tests for other rewritten literals; fix or list them.
- [ ] `./bin/dev build`, both test files, and `./bin/dev template-smoke --matrix` with generated-app tests.

## Propagation

likely

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-17)
- 2026-12-17: retitled from "Agent skill digest test fails intermittently in template smoke". The
  first spec guessed at the cause; this one records the verified cause.
- 2026-12-17: folded in generating the served agent skills from code (Steven: "fold it into 628").
  The static `SKILL.md` files mixed library protocol with app routes and were copied into every
  app; generating them from the library and the app's contracts removes the literal digests that
  generation broke.

## Notes

- Nightly run 49865571764 ran on master `d4cd66b91`, before tasks 623 to 627 merged. It also
  failed other generated-app tests whose causes are **not investigated** here:
  `FirstPaint_Should_MatchTheSettledShell` (6 of 6; tasks 624 and 625 changed that test since),
  `ChooseFiles_Should_OpenThePicker_And_SpaceTheActions` (5 of 6), and once each
  `Checkbox_Label_Should_Align_Beside_Box_And_Toggle_On_Click`, `CtrlK_Should_ShowAsk_And_TheKeyState`,
  `Dual_Route_Should_List_Session_And_Bearer_As_Alternatives`,
  `Home_Page_Context_Carries_Title_Purpose_Tools_And_Headings`,
  `PageContext_Should_Redact_Fingerprint_Key_Suffix_And_Email`,
  `SubmitFeedback_Should_Require_Only_Members_Whose_Omission_Fails`,
  `WebMcp_Sections_Should_Cite_Only_Published_Tools_And_Routes`. They are out of scope for this
  task; the next nightly run after 623 to 627 shows which remain.
