## Session

Task 716 implementer, 2026-12-29
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-28T20:12:00Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 7d8224df-3c35-4b59-b7ff-d8cc4945482c, max-turns 120, artifacts verdict.json — 2026-12-28T20:16:01Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T20:39:34Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T20:57:36Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T21:26:27Z

## Goal (implementer restatement)

### CI fix pass 4

- Fix the two dev-cli-tests failures in ci (fast) run 52384416334.
- Use an identifier for the managed certificate parameter in both AppHost paths.
- Keep the domain publish test outside the combined publish safety suite filter.

### Round 2 fix

- M5. Correct the `dev open` and smoke host rules in `tw-deploy` and both Azure references. Drop the copied query and name `DeployAca.BuildPublicAppArguments`.

### Round 1 fixes

- Open the live SNI binding or the Azure FQDN and keep smoke on the configured host.
- Show DNS cleanup on manual and successful removal.
- Give the scoped certificate deletion command on failed or canceled issuance.
- Update the Design regions and deployment guide.

### Original goal

- Give an Azure Container Apps deployment its own domain name

### Description

A deployed app answers only at the address Azure makes up, `ingress.<environment default domain>`. The template can allow a custom domain for passkeys (`passkey-rp-host`), but nothing binds the name or its certificate to the container app. A binding made by hand is not in the published Bicep, so the next `dev deploy` can remove it.

The first instance is live on `aca-neon` and needs its name before people join: passkeys belong to the host they are made on, and Microsoft 365 redirect addresses name it too.

### Propagation

required

### Decisions

- **One setting names the public host.** The operator sets it once, as an AppHost user secret or in the environment, and the release deploy job can set it as a variable. It binds the domain and allows the host for passkeys. Do not keep a second setting that must be given the same value.
- **Both Azure targets,** `aca` and `aca-neon`, on the app that is public: the ingress, or web-server without the yarp flag.
- **Without the setting nothing changes.** The published output stays the same.
- **The Azure address keeps working** and stays allowed for passkeys, so an administrator can still get in there during the move.
- **The certificate is Azure's free managed one.** No certificate file, no secret.
- **`dev deploy` leads the operator.** It says which DNS records are missing, with exact names and values, before it changes anything. Once the records are there, the same command finishes the job. Running it again later keeps the binding.

### Known facts

- `Aspire.Hosting.Azure.AppContainers` 17.0.2 has `ContainerApp.ConfigureCustomDomain(customDomain, certificateName)`. Its documentation describes several deployments: first with an empty certificate name, then the managed certificate, then with its name.
- `aca-neon` already configures the ingress in `PublishAsAzureContainerApp` (`ingress-resource.cs`).
- `Authentication:Entra:PublicOrigin` is a separate setting on purpose; its Design text in `ingress-resource.cs` says why. `dev deploy` may warn when it names another host than the custom domain.

Check in Microsoft's documentation before building, and record the source: the records Azure asks for (`CNAME` and `asuid` `TXT`), when it checks them, how a managed certificate is created and renewed, and what a DNS proxy such as Cloudflare's does to that.

### Requirements

- A value that is not a bare DNS name refuses the deploy, as `passkey-rp-host` does.
- A deploy that stops halfway can be repeated.
- The smoke test asks the custom domain once it is bound, and the final line prints it.
- `dev open` opens the custom domain when there is one.
- `dev deprovision` says that the DNS records stay and should be removed.
- The guide explains the move of a live app to a new host: passkeys do not come along. When only existing accounts may use passkeys, an administrator opens sign-up for a moment, makes an account on the new host, gives it the Administrator role from the old address, closes sign-up and locks the old account.

### Checklist

- One setting for the public host, bound on both Azure targets
- DNS check with exact records, before anything changes
- Managed certificate, created once and kept by later deploys
- Passkey host, smoke, `dev open` and `dev deprovision` follow the setting
- Release deploy job accepts it as an optional variable
- `tw-deploy` guide: setup, the DNS records, and moving a live app
- Tests on the published output with and without the setting, both targets, with and without yarp
- Tests for the DNS check: missing, wrong, proxied and correct records

### Out of scope

- A deploy to a real subscription. Results give the commands an operator runs, and what each step should print.
- A root domain without a subdomain, and more than one custom domain.
- Creating DNS records for the operator.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Blocked — open M5
- Round 3: Done
- Round 4: Done
## Notes

The existing AppHost parameter `Parameters:passkey-rp-host` and optional release variable `PASSKEY_RP_HOST` already reach both Azure deploy targets. The generated CLI and AppHost compile the same host validation and certificate naming code. A first deployment without the setting is necessary because Azure assigns the verification ID and ingress FQDN. No subscription was used.

[Microsoft's managed certificate guide](https://learn.microsoft.com/azure/container-apps/custom-domains-managed-certificates) specifies the direct CNAME and asuid TXT before registration. Keep the alias direct and public HTTP ingress accessible to DigiCert for issuance and automatic renewal. Cloudflare proxying or flattening hides the alias. [Hostname add](https://learn.microsoft.com/cli/azure/containerapp/hostname) registers the validated name without binding. [Environment certificate create](https://learn.microsoft.com/cli/azure/containerapp/env/certificate) requests the managed certificate with CNAME validation. The installed Azure CLI returns before issuance finishes. The deploy waits for Succeeded before applying Aspire's SNI binding.

The first publish test exposed a stale host inherited from Aspire deployment state. Publish now uses the same current-configuration lookup as Entra and the tests use isolated, deliberately stale state. The test files are Jaribu project tests without a standalone guard. The CLI supports their paths via the test files parameter.

## Results

Give an existing Azure Container App a public subdomain by setting `passkey-rp-host`. Both Azure targets check DNS before making changes, register the name, request or reuse a managed certificate and publish the HTTPS binding on the public app. The Azure address stays available for passkeys. Smoke checks the configured address. `dev open` reads the live SNI binding and uses the Azure address until the binding exists. Failed or canceled issuance prints a scoped certificate removal command. Both manual and successful teardown identify the configured DNS records to remove.

### How to validate

- Smoke on an existing deployment with `dotnet user-secrets set 'Parameters:passkey-rp-host' app.example.com --project source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj` using a subdomain you own. Expect the setting to be saved. For a new deployment first run `dev deploy --target aca-neon --no-browser` without the setting and expect the Azure URL.
- Run `dev deploy --target aca-neon --no-browser` (or substitute `aca`). Expect a direct CNAME to the Azure FQDN and TXT at `asuid.app.example.com` with the verification ID. Missing, wrong or proxied records stop the command before publish.
- Add those records, then repeat the command. Expect certificate request, ready, successful HTTPS smoke and the custom URL. Repeat to see ready without another request. Interrupt after registration or issuance and repeat to resume.
- Run `dev open --target aca-neon --no-browser`. Expect the custom URL. Verify passkey creation at the new host and existing access at the Azure address. On a disposable deployment only, `dev deprovision --target aca-neon` should remind you to remove both records.
- `dotnet run --file tools/dev-cli/dev.cs -- self-install` passed after fixing naming and style diagnostics.
- `./bin/dev build` passed with 0 warnings and 0 errors after fixing two style diagnostics.
- `./bin/dev test` ran the following files together after the stale-state fix.
  - `tests/tools/dev-cli-tests/aca-dns-tests.cs` passed.
  - `tests/container-apps/aspire/aspire-tests/aca-domain-publish-tests.cs` passed on both Azure targets with and without the setting.
  - `tests/container-apps/aspire/aspire-tests/entra-publish-tests.cs` passed.
- `./bin/dev template-smoke --matrix` passed for all eight build variants and the dotted-name generation.
- In generated SmokeNoYarp's aspire-tests directory, `./bin/Release/net11.0/aspire-tests --filter-class AcaDomainPublish_Given_` passed both tests in aca-domain-publish-tests.cs, with and without the setting on both targets.
- `./bin/dev lint-skills` passed 17 skills and both eval files with the pinned Vally 0.19.0 installed under /tmp because the current Node shim lacked it.
- `./bin/dev check-version` passed for 2.0.0-beta.49.
- `env 'Parameters__passkey-rp-host=app.example.com' ./bin/dev publish aca` passed 15 production safety tests.
- `env 'Parameters__passkey-rp-host=app.example.com' ./bin/dev publish aca-neon` passed 7 production safety tests.
- `ganda repo audit --fix` passed 50 checks with 0 failures and 4 warnings (build-settings, gitignore-scope, workflow-settings and written-paths).

#### Round 1 fixes

- Smoke with `dev open --target aca-neon --no-browser` before binding and after binding from a checkout without the host setting. Expect the Azure URL first and the custom URL after binding.
- On a disposable deployment with the host configured, expect both the successful destroy output and the manual cleanup instructions to name the CNAME and asuid TXT. For failed or canceled issuance, expect the environment, group, subscription and certificate in the suggested deletion command.
- Exercised the query with the installed Azure CLI JMESPath and TSV formatter on synthetic app responses. Absent and Disabled domains produced an empty third field. SniEnabled produced the custom hostname. No live subscription used.
- `dotnet run --file tools/dev-cli/dev.cs -- self-install` passed after correcting the message helper return type.
- `./bin/dev build` passed with 0 warnings and 0 errors after correcting TWA0023 in the new test.
- `./bin/dev test` ran both project test files together via the files parameter. Neither has a standalone runfile guard.
  - `tests/tools/dev-cli-tests/deploy-operate-container-apps-given-tests.cs` passed.
  - `tests/tools/dev-cli-tests/aspire-deploy-operator-text-given-tests.cs` passed.
- `./bin/dev lint-skills` passed all 17 skills and both eval files using the pinned Vally under /tmp/t716vally.
- `./bin/dev check-version` passed for 2.0.0-beta.49.
- `./bin/dev template-smoke` passed for the generated default app and its CLI and tests.
- `ganda repo audit --fix` passed 50 checks with 0 failures and 4 warnings (build-settings, gitignore-scope, workflow-settings and written-paths).

#### Round 2 fix

- M5. The deployment skill now points to `DeployAca.BuildPublicAppArguments` instead of copying its query. Both Azure guides distinguish the live binding from the configured smoke host.
- Smoke by comparing the three changed guides in SmokeDefault with their sources using `cmp` after replacing `TimeWarp.Architecture` with `SmokeDefault`. Expect identical files. All three matched.
- `./bin/dev build` passed with zero warnings and errors. This documentation fix changed no test files and M5 named none.
- `./bin/dev lint-skills` passed for all 17 skills and both eval files with Vally 0.19.0 from /tmp/t716vally.
- `./bin/dev check-version` passed for 2.0.0-beta.49.
- `./bin/dev template-smoke` passed for the default app and dotted name.
- `ganda repo audit --fix` passed 50 checks with zero failures and four warnings (build-settings, gitignore-scope, workflow-settings and written-paths).

#### CI fix pass 4

[Run 52384416334](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/52384416334) failed two fast checks. Both AppHost paths now use the same constant for the managed certificate parameter. The domain test publishes its own fixtures, so its class now follows the Entra parameter test naming pattern and stays outside the four target safety suites.

- `./bin/dev build` passed with zero warnings and errors.
- Smoke with one `./bin/dev test` call using all three paths below. These are project tests without standalone guards. All three passed.
  - `tests/container-apps/aspire/aspire-tests/aca-domain-publish-tests.cs` passed. Expect both Azure targets to bind only with a configured host.
  - `tests/tools/dev-cli-tests/aspire-deploy-parameters-given-tests.cs` passed. Expect identifier arguments and unchanged required parameters.
  - `tests/tools/dev-cli-tests/aspire-publish-targets-tests.cs` passed. Expect exactly four target suites in the combined filter.
- `ganda repo audit --fix` passed 50 checks with zero failures and four warnings (build-settings, gitignore-scope, workflow-settings and written-paths).

### Review

- Round 1, effort 2, roster `general`, commit `5a645c92e`: 2 bugs and 2 suggestions open (M1 to M4). The fix pass addressed M1 through M4 with live host lookup, DNS reminders on both paths, certificate recovery guidance and matching Design regions. Findings are in `review/round-1/`, scope and roster in `review/review-framework.md`.
- Round 2, effort 2, roster `general`, commit `498fe2dfc`: M1 to M4 are fixed. One new suggestion is open: M5, the `tw-deploy` skill text still gives the old `dev open` query and URL rule. The round 2 fix addressed M5 in the skill and both Azure guides. Findings are in `review/round-2/`.
- Round 3, effort 2, roster `general`, commit `d9e355cef`: M5 is fixed and there are no new findings. Final counts: 2 bugs and 3 suggestions fixed, 0 open, 0 wontfix. Disposition: `clean`. Findings are in `review/round-3/`.
- Round 4, effort 1, roster `general`, commit `3dbf69b7e`: reviewed CI fix pass 4 (`7242135cb`). The two failing `dev-cli-tests` checks are met by the code and were not edited, and the renamed domain test still runs in the integration CI leg. No new findings. Final counts: 2 bugs and 3 suggestions fixed, 0 open, 0 wontfix. Disposition: `clean`. Findings are in `review/round-4/`.
