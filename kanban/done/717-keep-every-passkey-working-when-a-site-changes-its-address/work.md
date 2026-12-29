## Session

Task 717 implementer, 2026-12-29, uncapped.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-29T12:56:22Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session ca538cef-a8da-4831-b134-1e3e4572bb60, max-turns 200, artifacts verdict.json — 2026-12-29T13:00:53Z

- Fix pass 2, 2026-12-29. Addressed round 1 findings M1 through M6.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-29T13:24:36Z

- Fix pass 3, 2026-12-29. Address round 2 findings M7 through M9.
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-29T13:58:13Z

- Fix pass 4, 2026-12-29. Restore AppHost parameter scan agreement for the two defaulted Azure domain parameters flagged by CI run 52536485209.
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-29T14:25:07Z

## Goal (implementer restatement)

Keep every passkey working when a site changes its address
An app must be able to move to a new subdomain, or to a completely new domain, and every
existing passkey must still sign in there. Users do nothing: no new passkey, no email, no
other personal information. An account can consist of one passkey and nothing else, so a
rename must not cost that person the account.
- **RP ID apart from the host.** An operator can set the RP ID separately from the public host. When it is not set, a host is its own RP ID, exactly as today.
- **One RP ID per public host.** A sign-in request can name only one RP ID, so passkeys made under two RP IDs cannot be offered together. New passkeys made after a rename use the same permanent RP ID as the old ones.
- **Existing deployments lose nothing.** An app whose passkeys were made for `app.example.com` keeps that as its RP ID and lists its later addresses as related origins. Never change the RP ID of a running app automatically. The guide says that changing it orphans the existing passkeys.
- **Exact list of our own origins.** The server accepts a signature only from a listed origin, old or new, and refuses every other one, including other subdomains of the RP ID's domain: those may be run by someone else. Partition the origins by RP ID. The Design region of `WebAuthnOptions` explains why today's flat `AllowedOrigins` list is not enough for this.
- **The challenge, one-time use, RP ID hash and signature checks stay as they are.**
- **`/.well-known/webauthn`.** The app serves it, generated from the same configured origins, when the request's host is the RP ID. The browser fetches it from the RP ID's own host. When something else serves that host (a marketing site at the bare domain), the operator has to publish the file there, so print or document its exact content.
- **Refuse a bad RP ID at startup and before a deploy:** one that is neither the host, a parent of it, nor covered by related origins, and a public suffix such as `com` or a cloud provider's shared domain.
- **Browsers without Related Origin Requests.** Chrome and Edge have it since 128 and Safari since 18. Firefox did not have it in January 2026; check again. There, on a new domain, show a message that names the old address to sign in at instead of a raw browser error. The old address keeps serving sign-in, so no Firefox user is locked out. Changing only the subdomain works in every browser.
- Setting for the RP ID apart from the host, its validator, and the origins per RP ID
- `WebAuthnRelyingPartySelection` maps a host to its RP ID and origins
- Serve `/.well-known/webauthn`
- AppHost parameter and `dev deploy` for Azure Container Apps, compose and Kubernetes; `passkey-rp-host` keeps its present meaning when the new parameter is not set
- Clear message on a browser that refuses the old passkey on the new domain
- Update `skills/tw-deploy/references/passkey-hosts.md`: choosing the permanent RP ID before the first user signs up, moving to a new subdomain, moving to a new domain, and that the old domain must stay registered and keep serving the file. Rewrite "Move a live app", which now tells the operator to create a new account
- Update the Design regions that say a passkey is bound to the exact host
- A passkey made on one subdomain signs in on another under a parent RP ID
- A passkey made on the old domain signs in on the new one, to the same account
- An unlisted origin is refused, both a foreign one and a sibling subdomain, for sign-in and for registration
- An origin listed for one RP ID is refused for another
- With the new setting absent, today's behaviour is unchanged, `localhost` included
- One real browser run of a move to another domain, with a virtual authenticator and two local host names over https

- M7 Keep the Azure-assigned address out of CustomHosts and cover the move in the guide and publish tests.
- M8 Print the DNS cleanup reminder for each custom host on both deprovision paths.
- M9 Name passkey-origins and the rejected host and explain the ACA subdomain restriction.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6
- Round 2: Blocked — open M7, M8, M9
- Round 3: Done
- Round 4: Done
## Notes

- Chose one site per RP ID. Each site lists exact origins and must include both its public host and a native address for browsers without related origin support. The first native origin supplies the fallback address. No credential, verification or database changes.
- The shared runtime and deployment validator reads the embedded [Public Suffix List](https://publicsuffix.org/list/public_suffix_list.dat), snapshot 2026-12-23, including private suffixes. Refresh the file from that URL to pick up future changes. Azure Container Apps' shared domain also has an explicit check.
- [Mozilla's implementation record](https://bugzilla.mozilla.org/show_bug.cgi?id=2010193) supersedes the January Firefox note. The fallback uses ceremony failures instead of a browser version test.
- Playwright CLI with Chromium, one CTAP2 internal resident virtual authenticator with user verification, two HTTPS names mapped to the same loopback web-server on port 63717, development certificate errors ignored. Registered at old-name.test using the app's CreateCredential, cleared cookies, then used GetCredential on new-name.test. Both completions returned principal 01a2c1d2-5b39-7b14-9b30-c30f27ccabfc. The authenticator reported one credential for old-name.test and signCount 2. No browser origin overrides or request interception during this move. A separate simulated SecurityError on /Login exercised the fallback.

- M1 and M4. ACA preflight and both AppHost edges share one distinct subdomain list. Check DNS before confirmation and prepare each registration and managed certificate before deployment. Tested generated files locally without deploying to Azure.
- M2 and M3. Supplemental suffix rules cover shared Azure regions. Only SecurityError selects the original address, with separate creation guidance. Dismissing a prompt keeps its usual message.
- M5 and M6. Documented release variables and restored the trust decisions about request hosts, localhost and public host discovery. The agreement tests check both new parameters and the deploy variable inventory.

- M7. Exclude names ending in `.azurecontainerapps.io` from DNS checks, custom bindings and managed certificates. Keep the original FQDN in the site's RP ID and exact origins. Verified generated Bicep locally without changing live Azure resources.
- M8. Deploy and deprovision resolve the same ordered list from environment settings or AppHost secrets. Both success and manual removal reminders cover each custom host.
- M9. A root-domain origin reports the rejected name and `passkey-origins`. The guide documents the direct CNAME requirement and the Azure FQDN move.

## Results

Operators can now keep a permanent passkey RP ID while changing a public host on Azure Container Apps, compose or Kubernetes. The server selects exact origins per RP ID, serves the related-origin document on that ID's host, and offers the original sign-in address when cross-domain use fails. Azure retains HTTPS bindings for custom sign-in subdomains and continues serving its default address without a custom certificate. Deprovisioning lists the DNS records to remove for every custom host. Cancelling the browser prompt keeps the usual dismissal message. Existing host-based defaults remain available. The deployment guide covers both moves, external hosting of the document and continued ownership of the old domain. See the [login fallback](evidence/login.png) and [evidence notes](evidence/readme.md).

### How to validate

- Smoke — configure the two addresses in the deployment guide, register on the original domain, clear cookies and sign in at the new domain. Fetch `/.well-known/webauthn` from each host. Repeat with a parent RP ID and two subdomains.
- Expect — the same principal signs in without a second credential. Only the RP ID host returns the JSON origin list. Unlisted origins fail registration and sign-in. A browser refusing related origins sees the old sign-in address.
- `./bin/dev build` passed with 0 errors and 0 warnings after correcting identifier, comparison and formatting diagnostics.
- `./bin/dev test` ran the following six project test files in one call. These are project classes without standalone runfile guards. All 50 tests passed across 11 classes.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/passkey-host-selection-tests.cs` passed 10.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/web-authn-options-validator-tests.cs` passed 8.
  - `tests/tools/dev-cli-tests/deploy-pipeline-tests.cs` passed 19.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/web-authn-relying-party-selection-tests.cs` passed 3.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/passkey-registration-tests.cs` passed 8.
  - `tests/container-apps/web/web-server-integration-tests/open-api-served-route-coverage-tests.cs` passed 2.
- `./bin/dev lint-skills` passed all 17 skills and both eval files using the pinned Vally 0.19.0 from a temporary install.
- `./bin/dev run` found port 22124 already in use. `aspire run --isolated` started the AppHost on separate ports. The HTTPS browser proof above used the built web-server directly on loopback.
- Repeated both Playwright checks through the isolated Aspire HTTPS ingress on port 42823. Both ceremonies returned principal 01a2c1d8-8ae1-73ac-ad32-dcd94868f4b2 with one credential and signCount 2. The screenshot matches the direct run.
- `ganda repo audit --fix` passed 50 checks with zero failures after renaming the downloaded list to public-suffix-list.dat. Verified all four project references still resolve to the same data and logical resource. The four nonblocking warnings concern build settings, gitignore scope, workflow settings and written paths.


#### Fix pass 2

- Smoke — publish the example move to both ACA targets, compose and Kubernetes. Exercise SecurityError and NotAllowedError on a related origin during registration and sign-in.
- Expect — the site settings preserve the original RP ID, both Azure names have certificate bindings, and only a browser refusal offers the original address.
- `./bin/dev build` passed with zero errors and warnings after fixing test identifier and explicit type diagnostics.
- `./bin/dev test` ran these five project files together, 40 tests passed in 10 classes. None has a standalone runfile guard.
  - `tests/container-apps/aspire/aspire-tests/aca-domain-publish-tests.cs` passed 3.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/web-authn-options-validator-tests.cs` passed 8.
  - `tests/container-apps/web/web-spa-integration-tests/features/identity/passkey-ceremony-failure-tests.cs` passed 6.
  - `tests/tools/dev-cli-tests/deploy-operate-app-host-agreement-given-tests.cs` passed 4.
  - `tests/tools/dev-cli-tests/deploy-pipeline-tests.cs` passed 19.
- `./bin/dev lint-skills` passed using Vally 0.19.0.
- `./bin/dev template-smoke` passed the default generated app build, CLI and generated test checks.
- `ganda repo audit --fix` passed 50 checks with zero failures. The four existing warnings cover build settings, gitignore scope, workflow settings and written paths.

#### Fix pass 3

- Smoke — publish the guide's default Azure address move to ACA. Check the generated custom domains and certificates. Exercise cleanup with two custom names and validation with a root-domain origin.
- Expect — keep the Azure address as RP ID and first origin. Bind only the new custom name. Both cleanup paths name each custom CNAME and verification TXT record. The root-domain error names the rejected origin host and setting.
- `./bin/dev build` passed with zero errors and warnings, including after aligning blank environment value handling with publish.
- `./bin/dev test` ran these three project files together. All 19 tests passed. None has a standalone runfile guard.
  - `tests/container-apps/aspire/aspire-tests/aca-domain-publish-tests.cs` passed 3.
  - `tests/tools/dev-cli-tests/aca-dns-tests.cs` passed 7.
  - `tests/tools/dev-cli-tests/aspire-deploy-operator-text-given-tests.cs` passed 9.
- `./bin/dev lint-skills` passed 17 skills and two evaluation files with Vally 0.19.0.
- `./bin/dev template-smoke` passed the default app and CLI builds, 15 standalone tests and 734 generated project tests.
- `ganda repo audit --fix` passed 50 checks with zero failures. Four existing warnings cover build settings, gitignore scope, workflow settings and written paths.

#### Fix pass 4

CI run [52536485209](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/52536485209/job/162550700235) rejected two computed names in AcaDomains. Compute each name before calling AddParameter so the source scan recognizes both defaulted parameters. The suffixes, defaults and certificate bindings stay unchanged.

- Smoke — run the deployment parameter tests against the AppHost source.
- Expect — every AddParameter call starts with an identifier and the required Kubernetes and secret parameter sets still match.
- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/tools/dev-cli-tests/aspire-deploy-parameters-given-tests.cs --no-build` passed all 15 tests including KubernetesRequiredParameters_Should_MatchTheAppHostsValuelessParameters. This project file has no standalone runfile guard.
- `ganda repo audit --fix` passed with 49 checks, zero failures and five notices covering build settings, gitignore scope, task 718 in another live walk, workflow settings and written paths.

### Review disposition

- Four rounds, roster `general`. Round 3 reviewed fix pass 3 (`1ec0d5360`) at `8f25bfdfd`. Round 4 reviewed fix pass 4 (`7192828d6`) at `91943ae91`.
- M1 through M9 are fixed. M10 and M11 are nits, recorded as wontfix. Final counts: 5 bugs, 2 suggestions and 2 nits fixed, 2 nits wontfix, 0 open.
- M10: two Design regions say `dev deploy` copies "the passkey host and four Entra parameters" from user secrets. It also copies the RP ID and origins. The code and the operator guide are correct, so the comment does not hold the walk. Correct it the next time either file changes.
- M11: the Design region in `aspire-deploy-parameters-given-tests.cs` says every AddParameter names a constants.cs identifier first. Two calls in `aca-domains.cs` now pass a local variable. The scan still catches a parameter without a value, because a name outside constants.cs fails its lookup. Correct the comment the next time the file changes.
- Disposition: `accepted-exceptions`. See `review/disposition.md` and `review/round-4/`.
