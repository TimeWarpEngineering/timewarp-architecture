# RR-dev-cli-02 by grok-4.7 (reviewer-grok)

I'll judge only RR-dev-cli-02 against the review standard, the finding's evidence, and the cited code.

The finding claims `dev deploy` skips the Microsoft 365 client secret for compose and kubernetes. I'll read the cited preflight, environment, and AppHost code next.

RR-dev-cli-02 Revise

The secret-copy split is real. `AddAzureUserSecretEnvironment` (`aspire-deploy-environment.cs:43-53`) is the only copy of `Parameters:entra-client-secret`, and `aspire-deploy-preflight.cs:154-187` calls it only when `ProbesAzureAccount` is true (`aspire-deploy.cs:87-88`: `aca`, and `aca-neon` except migrate). `aspire deploy` is always `--environment Production` (`aspire-deploy.cs:36,70`). Aspire 17.0.2 `AddConfiguredUserSecrets` loads `dotnet user-secrets` only when `IsDevelopment()` is true, and `ImportLegacyUserSecretsIfNeeded` is the same, so a Production AppHost does not see that store. `AddPublishedEntraSettings` (`web-server-resource.cs:171-179`) then falls through to the placeholder `unused`. Compose and Kubernetes therefore ignore an AppHost user secret. That part of the claim holds.

The trigger and the impact do not. `entra-client-id` is `AddParameter(name, "", publishValueAsDefault: true)` (`web-server-resource.cs:178`). In Aspire 17.0.2 that overload sets `Default` to a `ConstantParameterDefault` and the value callback returns that constant. It never calls `GetParameterValue`, so configuration is ignored. The same pattern is why `ingress-resource.cs:100-102` and `:312-314` read `Parameters:ingress-port` before calling `AddParameter`. A client id in AppHost user secrets, in `Parameters__entra-client-id`, or in appsettings does not change the published value on any target, including Azure. `EntraAuthenticationOptions.IsWired` is false when `ClientId` is empty (`entra-authentication-options-application.cs:47`), and the validator allows a placeholder secret in that case (`entra-authentication-options-validator-application.cs:6-8`). The deployment comes up with Microsoft 365 off. Nothing calls Microsoft, so there is no `invalid_client`.

Moving the secret copy next to `CopyPasskeyHostWhenUnset` would put the real secret on Compose and Kubernetes and would still leave the client id empty. Copying `Parameters:entra-client-id` into the process environment would not wire it either, until `AddPublishedEntraSettings` reads that configuration and passes the string into `AddParameter`. `dev entra setup` writes `Authentication:Entra:ClientSecret` on the web-server project (`entra-setup.cs:35`), which is a different store from the AppHost `Parameters:entra-client-secret` this path reads.

Corrected claim: `dev deploy` copies the AppHost user secret `Parameters:entra-client-secret` only for `aca` and `aca-neon`, so Compose and Kubernetes publish `unused`. That does not fail Microsoft 365 sign-in today, because `entra-client-id` is the literal `""` and `publishValueAsDefault` does not read configuration, so Microsoft 365 stays unwired on every target. Read the client id and public origin from configuration at the `AddParameter` call, and copy the client secret for every deploy target. Once the client id can be set, a leftover `unused` secret does fail with `invalid_client`.

Status: complete
