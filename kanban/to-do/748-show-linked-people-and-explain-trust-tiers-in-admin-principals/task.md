# Show linked people and explain trust tiers in Admin Principals

## Description

An administrator sees several agents named `linked-agent` with Trust set to `Keyed`. The grid gives no way to tell which people approved links to those agents. Show the relationships in the shared Architecture template and explain the trust labels where they appear.

## Checklist

- [ ] Add **Linked to** and **Link status** to Admin → Principals. For each approved link show the person's display name and link to their principal details when permitted. Represent multiple links without silently choosing one. Show independent agents clearly and leave these fields inapplicable for human rows.
- [ ] Use stored agent–human relationships. Clearly distinguish pending requests from approvals. Denied or revoked links must never appear as current connections. Keep link approval, delegated permissions, trust tier and Active separate.
- [ ] Enforce existing principal and profile permissions on the server, including `admin.profiles.read` for names. Use a safe fallback for missing or restricted names. Verify that restricted names cannot leak through the response, links or tooltips.
- [ ] Explain each trust tier with an accessible tooltip or equivalent help that works with pointer, keyboard and touch. Use the meanings below.
- [ ] Update agent onboarding to request a meaningful, distinguishable nickname instead of hardcoding `linked-agent`. Preserve existing names and show the correct relationships even for duplicate nicknames.
- [ ] Test the list response, permission boundaries, link states and onboarding. Verify the grid and trust help on desktop and phone with two identically named agents linked to different people.

## Session

- Created: 01a2cf86-b9df-7081-8162-2f6af60501ff (2027-01-02)

## Notes

Use `TrustTier` and `Principal` in `source/libraries/timewarp-identity/principals/` as the source of truth. None is a reserved value. Provisional is the initial tier before attaching a credential. Keyed means a credential has been attached. Funded records successful payment settlement and can persist with a zero balance. Established is the reputation tier. Avoid promising an automatic promotion rule.

Start with `ListPrincipals`, `PrincipalsPage.razor`, the Agent Links feature and `agent-link-onboarding-prompt.cs`. Keep this change focused on presentation and naming. Preserve trust progression, link approval and authorization behavior.
