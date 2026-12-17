# Work — task 409

## Goal (implementer restatement)

A human (H) can let a linked agent (A) call the app's API for them. A never signs in as H and
never holds H's credentials: every request is A's own bearer token, which may name H as the
subject. Authorization uses H's rights limited by what H granted; audit records A as the actor
and H as the subject.

Acceptance:

1. The approved link stores a grant: nothing, "everything I can do", or a chosen set of H's
   permissions, plus an optional expiry. H sets it when approving or later, can change or clear
   it, and revoking the link ends it at once.
2. Credential management (`credential.manage.self`) and link management
   (`agent-link.manage.self`, which covers approve/deny/grant) are never delegable, whatever the
   grant says. A delegated token cannot request or approve links, so there are no chains.
3. At token issuance A may name H (`ActForPrincipalId`). Without an approved link that carries an
   unexpired grant the request is 403 `unapproved_delegation` and no token is issued. The token
   carries the subject and the link id beside the actor, and cannot outlive the grant expiry.
4. On every delegated request the effective rights are H's current permissions ∩ the grant −
   never-delegable. A lost right, a changed or cleared grant, an expiry, or a revoked link takes
   effect on the next request.
5. Caller resolution exposes subject and actor separately (`ICurrentPrincipalAccessor`,
   `AgentCaller`). "Whose data" reads the subject; "who did it" reads the actor. A delegated
   bearer plus a different principal's cookie resolves to no caller (fails closed).
6. Human-feature contracts H can call are reachable by a delegated agent; the route decision is
   recorded.
7. Changes made under delegation record actor and subject, and the app shows it where it
   already shows who changed something.
8. The agent-links page shows each linked agent's grant, expiry, and last use, and lets H change
   or revoke it.
9. No per-resource grants, per-action approvals, or step-up prompts.

Tests: allowed, beyond the grant, never-delegable, after H loses a right, after expiry, after
revoke, no link, a delegated bearer plus another principal's cookie.
