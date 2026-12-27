# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 31f37b614c3636352aa74abe03488ecf92ac4d83..bb7474222141f16f38e75531b7d9f70b5b49946e
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings

No findings on this axis.

## Reviewer notes

Reviewed the full diff against the task, the goal restatement and the RR-tests-02 finding. The restatement matches the task, so there is no misread.

Correctness: StartContainerAsync, including the builder's Build call that throws DockerUnavailableException, runs inside the try in FromContainerAsync, so that exception gets the guidance message. ResourceReaperException after the second attempt is now wrapped too. ConnectionString and AdminConnectionString are no longer nullable, so a caller cannot see a 'no database' state and decide for itself. Each Lazy holder keeps the failed task, so every test in a class fails with the same message without retrying Docker. An unreachable database set through a connection variable still fails with the Npgsql error.

Deletions: no [SKIP], ShouldSkip, SkipReason, IsCiEnvironment or SkipIfUnavailable remains outside kanban/. No assertion was removed or loosened; only the early returns went. Design comments that described the soft skip were removed or updated.

Tests without a database: the in-memory account merge cases, the generated role namespace check, the agent link model test and the separate key directory test never call the helper, so they do not depend on Docker.

New test: it passes a throwing delegate to the helper and checks the message and inner exception without contacting Docker. The template excludes the whole web-infrastructure-tests folder when postgres is off, so the new file needs no template change.

Record: the 105 recorded failures match my count of database test methods in the 14 affected files. The 28 failing classes plus the 2 passing ones match the 30 class runs. No gate or targeted command was run. No findings.
