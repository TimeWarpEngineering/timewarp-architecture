Model: claude-opus-5-6
Session: advisor consult (no session id in the output)
Role: operations

### Claude operations — 2027-01-01

**Overall:** Sound direction, but Decision 4's sleep loop breaks invariant 8 and must change before fold-in.

**Decision 1 (library):** A — same-context enqueue, pooler-legal SQL, no second dispatcher.

**Decision 2 (lock):** D — `RunDirectoryAsync` is transaction-scoped and reads Graph before locking. Keep the literal until all replicas move together.

**Decision 3 (contract):** B — but fix the SQL and fencing below first.

**Decision 4 (topology):** Third option, "A, event-driven" — host in web-server, without the 5-minute empty poll. Neon suspends after 5 idle minutes, so that poll keeps it awake: about 182 CU-hours a month at 0.25 CU, against 100 free. Wake on a post-commit signal, the earliest job, lease or schedule time, and startup, plus a rare safety sweep.

**Decision 5 (admin):** A — no new symbol; `AdminAccess` suffices for v1.

**Anything the author missed:**
- **Stranded work:** `MinReplicas = 0` stops retries and mail too, not just cron. ACA's HTTP cooldown is 300 seconds and ignores running jobs.
- **Deploy order:** `dev deploy` migrates after deploying, so the worker must tolerate missing tables.
- **Revision overlap:** `MaxReplicas = 1` is per revision. An old worker would mark new job types `dead`; claim only known types.
- **Enqueue:** tracked EF inserts don't emit `ON CONFLICT DO NOTHING`; a duplicate key would abort the domain write. Use explicit SQL and require an open transaction.
- **Claim SQL:** it never increments `attempt` on reclaim. Retry must clear `lease_until`.
- **Fencing:** completion, failure and cancel need a per-claim token, not just `worker_id` on heartbeats.
- **Heartbeat:** `Timeout=30` with 6 retries can outlast the 60-second lease; cap it.
- **Fallback:** `DirectoryMemory` waits, whereas Postgres fails fast with a 409. `TryEnterAsync` must not wait.
- **Retention:** none is defined; Neon Free has 1 GB.
- **Unverified:** I couldn't load Neon's pooling page; the repo reference doesn't mention advisory locks.
