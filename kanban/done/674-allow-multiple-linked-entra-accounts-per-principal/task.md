# Allow multiple linked Entra accounts per principal

## Description

Let one person explicitly link more than one Microsoft 365 account to the same Architecture principal, including distinct accounts from one tenant and accounts from different accepted tenants. Each active account can sign in to the same principal with the same application roles and permissions. The Entra account is a sign-in credential. Architecture continues to own authorization and the local profile.

## Checklist

- [x] Replace task 229's one-active-Entra-account restriction in the link and already-have-account paths. Preserve the canonical tenant ID and object ID pair and database uniqueness of each credential handle across principals. Existing credentials remain valid. Concurrent requests and repeated proof of the same already-linked account must leave one credential with the original owner.
- [x] Require an authenticated local session and fresh Entra proof for every new link, with the existing challenge binding, issuer validation, and effective tenant policy. Never match or auto-link by email, name, or domain. An identity owned by a different principal must not be silently reassigned or trigger an unintended merge. Preserve the safeguards of the intentional merge flow and cover both principals' credential sets, including revoked, inactive, merged, or quarantined cases. Protect the caller against confusion about which Entra account they proved.
- [x] List and distinguish each linked Microsoft 365 credential in the existing settings UI, with safe account and tenant labels and independent Link and Remove actions. Keep revocation per credential. Preserve the last-active-credential guard, revoked-handle reservation, and rejection of sign-in or reattachment with a revoked handle. Removing one account must leave other credentials usable.
- [x] Ensure every linked account resolves to the same principal and application roles. Record the specific credential used in the existing sign-in and credential usage audit path without storing tokens. Apply current tenant policy to each new sign-in. Entra roles, groups, organization authorization and profile synchronization are outside this scope.
- [x] Exercise both normal browser linking and sign-in with deterministic OIDC and persistence tests. Cover two identities in one tenant, two allowed tenants, equal object IDs from different tenants, matching email on distinct identities, disallowed tenant, invalid issuer, repeated and concurrent linking, identity already owned by another principal, intended merge safeguards, independent revocation, last credential and revoked-handle refusal. Verify the sign-in credential audit, identical principal permissions and UI labels. Run the applicable build, tests, audit and generated app smoke.
- [x] Update shipped identity and account guidance and any current comments that rely on task 229's single-account rule. Explain that each link grants another sign-in path to the same local roles, profile and principal.

## Notes

Start at EntraAccountLinker, EntraTicketProcessor, CredentialRules, the credential persistence index and the account credential UI. Keep test identities synthetic.

## Resume note

2026-12-29

```text
Launch note, 2026-12-29.

- Steven will test this by hand on the running development app with two real accounts from two different organizations. Both organizations are accepted. One of the two may already have signed in there and own a separate principal. Linking it must then lead to the intentional merge that exists today, with its safeguards, or to a message that says what to do. It must not be a dead end. Cover this case with a test, also when the caller already has another Microsoft 365 account linked.
- In Results, write the steps for that test in the order a person clicks them.
- Settings must make it easy to tell the linked accounts apart: account and organization, not only "Microsoft 365".
- Task 719 is running in another worktree. It rebuilds the Directory sync page and the Microsoft 365 setup guide and touches `NavMenu.razor`, `AuthenticationPage.razor`, `SignInState` and the entra-provisioning endpoints. Stay out of those unless this card needs them.
- Directory sync matches people by the linked tenant and object ID. Check that a principal with two linked accounts, one of them in the home organization, is still matched, updated and locked correctly, and that an account from another organization is never treated as a home directory person.
- Screenshots: save one for each changed page or component under the name the evidence rule gives, one readme line per file, plain names in a `covers` clause without file extensions.
```

2026-12-29

```text
Resume note, 2026-12-30: PR #928 is reviewed and parked only because it conflicts with master. Task 719 merged in between.

Merge origin/master into the task branch and resolve. One file conflicts, `web-server-open-api-excluded-routes.cs`:
- keep master's version of the list (719 removed the two `DirectoryPage.Route` entries and changed the two provisioning entries to `MicrosoftAdministration.ProtocolPath`);
- add this task's one new line for `ConfirmEntraMergeEndpoint.RoutePath`.

Then check what a clean text merge does not show:
- 719 replaced `DirectoryPage` by the feature slice `features/admin/directory-sync` and changed `directory-sync-tests.cs`. Make sure this task's rule still holds there: a person with two linked accounts is matched by the home organization's account, and an account of another organization is never treated as a home directory person.
- 719 added TWA0059, which rejects HTML written in server code. The build has to pass with it.
- `Directory.Build.props` changed on both sides. Keep one version that is not released yet.

Run the build, the tests this task touches, the directory sync tests and the template smoke again. Change nothing else.
```
