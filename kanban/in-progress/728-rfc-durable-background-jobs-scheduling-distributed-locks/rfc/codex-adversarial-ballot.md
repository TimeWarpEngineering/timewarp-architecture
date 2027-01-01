Model: gpt-6.3-astra
Session: 01a2d121-b5f4-7613-b719-2bbca531a296
Role: adversarial

### Codex adversarial — 2027-01-01

**Overall:** Reject the current lean as written. The proposed worker violates invariant 8, and the claim protocol permits stale writers.

**Decision 1 (library):** A — Conditional. `UseLicense` does not establish mandatory license redistribution. Migration guidance does not establish runtime incompatibility with transaction pooling. Neither claim is independently verified locally. Require a pinned TickerQ license review and pooled runtime integration test before recording either as disqualifying. First-party control remains defensible.

**Decision 2 (lock):** D — Preserve directory key `7831286459201` across rolling deployments. A single commit cannot coordinate running replicas. Lease expiry permits concurrent execution by a stalled former owner. Require fencing wherever exclusive writes matter.

**Decision 3 (contract):** B — Use stable, allowlisted contract identifiers. The claim SQL never increments `attempt` or quarantines exhausted rows. Atomically count expired claims, enforce the ceiling before dispatch, and issue a fresh claim token. Require that token and leased status on every heartbeat, completion and failure. `worker_id` alone permits stale completion after reacquisition.

**Decision 4 (topology):** Hybrid A+C — Wake locally after commit and use an external wake source for unattended schedules and recovery. Five-minute empty polling violates invariant 8. Default to one coalesced catch-up. Skip can silently discard an entire weekend’s digest. Define lateness tolerance so ordinary delayed wakeups still execute.

**Decision 5 (admin):** C — `permission-ids-contracts.cs:29–31` describes `AdminAccess` as navigation audience control. `RolesListPage` requires `AdminRolesRead`. Enforce dedicated jobs permissions server-side, separating observation from mutation.

**Anything the author missed:** EF entity staging does not establish `ON CONFLICT DO NOTHING` semantics. Prove duplicate enqueue preserves the surrounding domain transaction. Test ambiguous claim commits, cancellation racing completion, and dead-job replay against an occupied singleton key.
