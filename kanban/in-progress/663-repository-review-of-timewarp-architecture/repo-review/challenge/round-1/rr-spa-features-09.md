# RR-spa-features-09 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-features-09 against the review standard, the finding's evidence, and the cited code.

The page shows grant text and a Keep-expiry default. I'll check the server rules those claims depend on.

RR-spa-features-09 Revise

The expiry display and the refused default Save are real. The permission remedy is not.

Trigger. Produced. The expiry select offers "1 day from now" (`AgentLinksPage.razor:47-53`). `BeginEditGrant` selects Keep whenever `GrantExpiresAt` is set (`AgentLinksPage.razor:61`). `DraftExpiresAt` sends that same instant (`AgentLinksPage.razor:80-85`). Two days later that instant is in the past.

Impact. `GrantText` (`AgentLinksPage.razor:100-105`) and the "Can act for you" line (`AgentLinksPage.razor:209-211`) ignore expiry. The expiry line prints the past time through `WhenText` (`AgentLinksPage.razor:107-108`, `212-213`) and never says Expired. `IsDelegationActive` is false once `GrantExpiresAt <= now` (`agent-human-link-domain.cs:23-26`). `Expiry_Should_EndTheDelegation` shows an empty permission list and no active delegation after the clock passes. The stored grant remains, so the access line still describes it as current. The validator `IsFutureOrNull` (`set-agent-human-link-grant-contracts.cs:54-56`, `107-108`) and the handler (`set-agent-human-link-grant-handler-application.cs:75-78`) both refuse that instant. Keep of a future instant is accepted, and choosing 1, 7, or 30 days before Save is accepted. `SaveGrantAsync` clears `EditingGrantId` before the request (`AgentLinksPage.razor:89-91`), so the refusal closes the editor. The next "Change grant" reloads the stored row (`AgentLinksPage.razor:56-61`) and drops the other edits from that visit. That close-before-save is the same defect as RR-spa-features-03.

The unheld-permission sentence is a true observation and a wrong fix. Checkboxes list only ids the person holds and that are grantable (`AgentLinksPage.razor:32-35`, `229`). `DraftPermissionIds` is copied from the whole stored set (`AgentLinksPage.razor:60`) and Save sends that set (`AgentLinksPage.razor:90`). `AreGrantable` does not require the caller to hold the id, so the server stores it. `DelegationRules.Effective` is the human's current permissions intersected with the grant (`delegation-rules-contracts.cs:1-3`, `80-102`). `HumanLosesARight_Should_DropItOnTheNextCall` shows the lost right is already inert on the next call while the grant row stays. Sending the id preserves that ceiling. Sending only the listed checkboxes would drop it on an expiry-only Save.

Corrected claim: Violation. An expired agent grant is still described as current access, and Save of the editor's default Keep sends the past instant and is refused. Show Expired, and do not describe the grant as current access, when `GrantExpiresAt` is not in the future. When that instant has passed, select a future period instead of Keep. Close the editor only after success. A stored permission the person no longer holds stays in the payload and is omitted from the checkboxes; show it selected so Save keeps it unless the person clears it.

ORACLE_RESULT: Done

Status: complete
