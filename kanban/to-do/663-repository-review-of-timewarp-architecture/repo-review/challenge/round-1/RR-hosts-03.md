# RR-hosts-03 by grok-4.7 (reviewer-grok)

I'll judge only RR-hosts-03 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding claims a no-ingress app drops the custom passkey domain. I'll check the cited AppHost, template, and deploy code on master.

RR-hosts-03 Uphold

The only AppHost read of `Parameters:passkey-rp-host` is `ingress-resource.cs:327-334`, inside `AddPublishedImage`. `program.cs:92-97` calls `IngressResource.Add` only under `#if yarp`, and `.template.config/template.json:123-126` excludes that file when `(!yarp)`. The finding's `122-125` is a few lines high. The exclude entry is line 126.

`WebServerResource.PublishAsContainerAppsEdge` (`web-server-resource.cs:144-158`) is the no-ingress branch. On Azure Container Apps it sets `WebAuthnOptions__AllowedRpIds__0` to `web-server.<default domain>` only. On Compose and Kubernetes `ContainerAppPublicHost` is null (`publish-target.cs:186-191`), so it returns without writing any host. Neither path reads the parameter.

`constants.cs:39-41` says the AppHost emits that hostname whenever it is set and is not localhost, with no ingress condition. `dev deploy` is also unconditional: it validates the name (`deploy-pipeline.cs:120-123`, text says it is appended to `WebAuthnOptions:AllowedRpIds`), copies it (`aspire-deploy-preflight.cs:241-246`), and prints `Passkey host: …` (`deploy-runner.cs:88-91`). Nothing in web-server reads `passkey-rp-host`. `WebAuthnRelyingPartySelection.Select` returns the fixed 400 "Host not allowed" when the request host is not an exact allowlist entry.

That trigger is produced. `--yarp false` is a supported symbol (`SmokeNoYarp`, and `SmokeWebOnly` is the first instance repo's shape). The parameter is a normal deploy input, not a setup no repo has. The note that no org app with both was inspected does not make the pair constructed.

Checked non-counters: an empty or `localhost` value is skipped on both sides, so nothing is announced. With the ingress on, the same read does apply the host. A web-server user secret for `AllowedRpIds` would allow the host by another setting. It does not make this parameter take effect. An app with `web` off has no passkey surface. The break is web on and yarp off. Run mode ignores this parameter even with the ingress. `Ingress:PublicUrl` is that path, and it is not this claim.

The remedy holds. Put the read in `web-server-resource.cs`, which stays when yarp is off and web is on, and leave the ingress to add only its own generated host. Keep the existing index split (custom host at `__0`, generated host at `__1`) so the two names do not overwrite one key. `deploy-operate-app-host-agreement-given-tests.cs:51` only requires the identifier `PasskeyRpHostParameterName` somewhere in the AppHost sources, which `constants.cs:93` still satisfies after the ingress file is removed.

Status: complete
