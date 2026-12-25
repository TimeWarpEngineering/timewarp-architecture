# RR-slices-11 by grok-4.7 (reviewer-grok)

I'll judge only RR-slices-11 against the review standard, the finding's evidence, and the cited code.

The re-verify says the finding still holds. I'll read the cited types and check whether the shared version and the unread column are real.

RR-slices-11 Revise

The assistant and AI fields are public members of the published `SiteSettings` type and share its one version token. The written impact and the written fix do not match the code.

`TimeWarp.Identity` is packable (`timewarp-identity.csproj:4-6`). `SiteSettings` (`site-settings.cs:64-77`, `site-settings-model.cs:19-29`) stores `AssistantName`, `AiByokMode`, `AssistantScopeMode`, `ScopeInstructions`, and `AssistantEnabled` beside the sign-in policy. `AssistantNameRules`, `ScopeInstructionsRules`, `AiByokMode`, and `AssistantScopeMode` are public types in that package. `EfSiteSettingsStore.UpdateAsync` (`ef-site-settings-store-infrastructure.cs:74-81`) rejects a write whose `Version` is not the stored one. `UpdateSiteSettings` and each assistant handler (`update-assistant-name-handler-application.cs:40-53` and the enabled, personal-key, scope-mode, and scope-instructions handlers) compare the command version with that same token and return 409 on a mismatch. A policy save that wins leaves the assistant name in place (`update-site-settings-tests.cs`, `Policy_Save_Should_Leave_The_Assistant_Name`). The conflict is the 409, and the setters do not overwrite the other page's fields.

Trigger, produced: an authentication save and an assistant save loaded the same version, or `GetSiteSettings` wrote the row between them. That read writes when the intended-item list changes (`get-site-settings-handler-application.cs:67-76`) and advances the same token.

The api host references the package for `IPrincipalStore` and agent tokens and does not read these fields. The web app and agent-chat do. `ReadPolicyAsync` (`chat-target-resolver-application.cs:193-205`) reads `AiByokMode`, `AssistantScopeMode`, and `ScopeInstructions` through `ISiteSettingsStore`. Identity policy reads only the sign-in fields. `get-site-settings-contracts.cs:9-10` puts the store in the package so that read stays inside TWA0009. `SiteSettings`'s Purpose (`site-settings.cs:2-3`) names the assistant display name, and its Design (`site-settings.cs:6-12`) chooses one row and one concurrency token and says the row will accumulate further runtime policy.

`AuthenticationWiring` is web settings code. Its Design (`authentication-wiring-application.cs:14-20`) keeps the chat-target fact and the name. `EntraTenantAcceptanceInitialized` is stored, and its Design (`site-settings.cs:28-29`) keeps it so a migration does not rewrite the row. Product code does not branch on it. Tests assert it at `site-settings-tenant-acceptance-tests.cs:20` and `:110` and `update-site-settings-tests.cs:432`.

Corrected claim: Opportunity. The assistant and AI fields share the published `SiteSettings` row and its one version token, so an overlapping sign-in save and assistant save return 409. Keep the sign-in policy and `ISiteSettingsStore` in `TimeWarp.Identity`. Move the assistant fields to their own row and version only where agent-chat can still read them without a new settings-slice reference. Leave `AuthenticationWiring` and `EntraTenantAcceptanceInitialized` as they are. An existing database still needs a migration if the columns move. The split changes a published package and the schema, so it remains a routed choice. Change the Purpose line only if the fields actually leave.

Status: complete
