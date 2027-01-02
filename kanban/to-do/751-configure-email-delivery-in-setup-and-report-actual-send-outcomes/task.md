# Configure email delivery in Setup and report actual send outcomes

## Description

Guide admins through email setup in the walkthrough from 750 and extend /Admin/Mail for configuration and diagnostics. On arch.timewarp.work a feedback receipt and a completion notification appeared in Aspire logs only. The user saw "The filer was emailed" because Development returns Accepted even when PickupDirectory is empty. The UI must tell the operator and the filer what actually happened.

## Depends on

- 750
- 752

## Checklist

- [ ] Show active mode, readiness, purpose, consequences and next action on Setup. Explain which features use mail. Support a deliberate disabled choice, Development capture or logging, SMTP and Resend. Distinguish absent provider, incomplete configuration and intentionally disabled delivery. Keep inbound setup separate and conditional on a registered adapter.
- [ ] Guide the admin through provider selection, sender identity, relay or provider requirements, public links, delivery restrictions, allowed recipients and suppression storage. Let admins configure supported settings and verify effective values. Clearly explain operator-managed changes, adapter installation, secret references and restart needs. Never expose credentials or let a browser change bypass server policy.
- [ ] Offer Send test through the actual configured pipeline with a recipient, result, time, clear failure guidance and a link to captured messages when authorized. Preserve live fences, TLS, suppression and opt-out rules. Never silently send live mail on setup or fallback.
- [ ] Carry accurate outcomes through Admin Mail, feedback receipts, replies and status changes. Distinguish logged only, locally captured, fenced, suppressed, disabled/unconfigured, failed and accepted by a provider. Claim delivery only with delivery evidence. Keep the user's feedback saved even if sending fails. Avoid leaking admin details to filers.
- [ ] Verify each outcome with local test doubles, restricted users, configuration changes after completion and an end-to-end development walkthrough from Setup through Feedback into Mail Explorer. Include desktop and phone browser evidence. Use no real recipients.

## Propagation

required

## Notes

Use the shared Architecture template and the 726/736 contracts. Include TimeWarp Factory (timewarp-factory), CrunchIt and TimeWarp Financial in the propagation plan. Check generated configurations with and without optional adapters and document safe upgrade defaults. No downstream edits or live provider changes.

## Session

- Created: 01a2cf86-b9df-7081-8162-2f6af60501ff (2027-01-02)
