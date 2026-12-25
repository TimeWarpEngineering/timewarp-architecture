# Let an administrator lock and unlock an account

## Description

An administrator cannot lock a person or an agent out. The identity library can mark an account as quarantined, and sign-in already refuses such an account, but nothing in the product sets or clears that mark. Steven decided that this belongs in the template: "Locking someone out of an account should probably be in the template."

## Propagation

required

## Depends on

- 698

## Evidence

The cited code was read on master on 2026-12-25.

- `Principal.Quarantine()` and `ClearQuarantine()` are in `source/libraries/timewarp-identity/`. Only tests call them.
- `source/container-apps/web/features/admin/principals/` has only get, list, set-principal-roles and set-principal-agent-scopes. The admin pages show "Quarantined: yes/no" and cannot change it.
- The refusals already exist. The session cookie is checked in `web-server-authentication.cs:149`, agent tokens in `agent-token-authentication-scheme-server.cs:139-172` (including an agent acting for a locked person), and passkey and Microsoft 365 sign-in in their handlers.

## Requirements

- An administrator with `admin.principals.manage` can lock and unlock an account from its admin page. The API works for the same permission.
- After a lock, existing sessions and agent tokens stop working on their next request. Agents linked to a locked person can no longer act for them. Check a page that is already open with interactive server rendering, because its connection may outlive the cookie.
- The last administrator cannot be locked, and two administrators cannot lock each other at the same time. Use the shared rule from 698.
- Unlocking restores what the account had. Locking does not remove roles, credentials, links or data.
- Record who locked or unlocked the account and when, and show it on the admin page. Keep the history of earlier locks. An optional reason is allowed.
- The operation can be called by server code as well as by the page, so that an app's own directory sync can lock an account through the same rules and record. The record then names the sync instead of a person.
- A merged account cannot be locked or unlocked. The surviving account can.
- Use one word for this in the interface, the API and the documentation, and record the choice.

## Checklist

- [ ] Add the operations, the record with its migration, and the controls on the admin page with a confirmation.
- [ ] Test each way in after a lock: session cookie, passkey, Microsoft 365, agent token, and an agent acting for the person. Test them again after the unlock.
- [ ] Test that the last administrator is refused, and that two simultaneous locks leave one administrator.
- [ ] Test that a caller without the permission is refused, and that the record names the right actor and time.
- [ ] Run `dev template-smoke`.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

- CrunchIt 008-002 and 008-004 wait for this. Their directory sync locks people whose Microsoft account is disabled, and unlocks them when it is enabled again. Which accounts are locked is CrunchIt's decision and does not belong here.
- An administrator can be locked while another one remains. Decide whether they may lock themselves, and record the reason.

## Session

- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)
