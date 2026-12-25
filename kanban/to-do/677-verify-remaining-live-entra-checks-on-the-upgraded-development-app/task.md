# Verify remaining live Entra checks on the upgraded development app

## Description

Finish live verification of the existing development app after the in-place Microsoft Entra upgrade recorded in task 667. The administrator verified AzureADMultipleOrgs and the operator reported a successful native Crunchit sign-in. Preserve that registration and use the existing protected state.

## Depends on

- 667

## Blocker

Live checks require the Web.Server provisioning configuration used for the upgrade, an authorized administrator and interactive test accounts. Merging the browser guide alone does not activate the saved state.

## Checklist

- [ ] Start the existing app with `dev run` and restore its Web.Server settings using the protected journal and key. Confirm the trusted public HTTPS origin, existing client and organizations authority after restart. Stop on configuration drift and preserve the registration.
- [ ] Compare the client ID, redirects and credential metadata with the pre-upgrade evidence. Confirm the verified audience and the original home tenant plus Crunchit in the Restricted list. Record any limits on what can be verified.
- [ ] Verify native TimeWarp sign-in alongside the recorded Crunchit success, rejection of a third tenant, continued issuer validation and local passkey administrator recovery.
- [ ] With administrator approval, exercise a reversible SiteSettings tenant addition and removal. Verify the effect on subsequent sign-ins without restarting and restore the original Restricted list.
- [ ] Record sanitized evidence for each result in work.md. Exclude secrets, tokens and personal account details.

## Session

- Created: 01a2ab71-27fd-7511-bafa-04d7721ed812 (2026-12-25)

## Notes

See task 667 work.md under Live verification follow-up. The temporary provisioning credential was recorded as expiring on 2026-12-31 at 15:48:25 UTC. Check its validity before testing. Tasks 673 and 675 cover provisioning client setup and shared origin configuration. Task 669 covers first-time provisioning on a new app.
