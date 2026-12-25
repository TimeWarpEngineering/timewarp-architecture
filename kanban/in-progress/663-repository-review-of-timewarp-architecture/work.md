# Repository review of timewarp-architecture

## Notes

- Review state: `repo-review/state.md`. Boundaries and budgets: `repo-review/scope.md`.
- Result: `repo-review/recommendations.md` and `repo-review/proposed-architecture.md`.

## Session

- 2026-12-23 inventory unit: claude-opus-5-6 / 2b983df6-b8b7-4e04-bbc5-7dfce6f0c204
- 2026-12-23 boundary `identity` unit: claude-opus-5-6 / 2cf1f4f4-b384-4883-b2af-1ed9221ca962
- 2026-12-23 boundary `authz` unit: claude-opus-5-6 / 80cedd43-57a9-4756-961a-ac0c24805bdd
- 2026-12-23 boundary `payment` unit: claude-opus-5-6 / 182f2bf7-a597-4fa9-8279-f35f51e9b16b
- 2026-12-23 boundary `hosts` unit: claude-opus-5-6 / a1453e42-8fec-4720-bd56-54dc6312e396
- 2026-12-23 boundary `analyzers` unit: claude-opus-5-6 / 220988dc-9205-4afe-9046-7b4624017551
- 2026-12-23 boundary `slices` unit: claude-opus-5-6 / 3e5588ba-8e80-4378-a09b-4b9d5712f32d
- 2026-12-24 drift pass 1 re-verify unit: claude-opus-5-6 / f3a38ecd-c59d-467b-9c0b-8ce5719f2108
- 2026-12-24 drift pass 1 disposition unit: claude-opus-5-6 / 6906b5cc-c7d5-418d-96a0-cdf12a64b56d
- 2026-12-24 boundary `template` unit: claude-opus-5-6 / ccb6dcb4-809e-463e-bc1b-a0cae5afda4e
- 2026-12-24 boundary `spa-app` unit: claude-opus-5-6 / ff63e8ac-3c5a-4756-95b9-dd4456e48764
- 2026-12-24 boundary `spa-core` unit: claude-opus-5-6 / 2c37e520-58e1-47c7-9931-dfe39cfae4d0
- 2026-12-24 boundary `spa-features` unit: claude-opus-5-6 / 8c666f6e-7e7e-4127-9305-b18cc4b1deb3
- 2026-12-24 boundary `dev-cli` unit: claude-opus-5-6 / 7859c394-a01e-4f1d-af95-426b03a9c5bb
- 2026-12-24 boundary `tests` unit: claude-opus-5-6 / 6e04aa28-5649-4c2b-80f4-e997897c1030
- 2026-12-24 synthesis unit: claude-opus-5-6 / 21106e6e-b757-42ab-90f6-0e2bae3d23af
- 2026-12-25 disposition unit: claude-opus-5-6 / dd1b402f-ef67-41dd-b223-514df428a3ab
- 2026-12-25 recommendations unit: claude-opus-5-6 / e8c86670-2505-4b6f-ba56-5a26161904e1

## Owner decisions

Steven, 2026-12-25, accepted the recommendations made in `repo-review/disposition-drift-1.md`:

- RR-hosts-05: the developer chat hub is closed, with its page's access rule and the sender's name taken from the signed-in user. T23 no longer waits for a decision.
- RR-slices-11: the assistant settings stay in one row. No task.

Steven, 2026-12-25, also decided:

- RR-payment-11: a payment is granted only to a payer who proves control of the paying address with a signature. Only documenting the limit was rejected, because money would be exposed at once. This replaces T12 and is task 691.
- RR-template-02 (T44): will not be done as proposed. His name and the Unlicense are the defaults he wants. Only the repository address changes per app, and `ganda repo audit --fix` will correct it through a timewarp-ganda task. Task 690 was filed for T44 and is archived.
- RR-identity-01 (T13): refusing the merge was rejected. The person has proved both accounts are theirs, so the surviving account gets everything both had, all or nothing, and history keeps naming the retired account. Task 678 is rewritten as "Carry everything over when two accounts merge" and now also covers RR-identity-07. T14 proposed another refusal and is left to task 674.

## Tasks from the dropped findings

Steven, 2026-12-25, asked for these to be filed. They come from the findings whose corrected claims were never verified. The code was read on master, and nothing was reproduced, so each task starts with a reproduction.

| Task | Findings |
|---|---|
| 696 Never tell a buyer a payment was rejected when its outcome is unknown | RR-payment-05 |
| 697 Stop anonymous checkouts from blocking checkout for everyone | RR-payment-06 |
| 698 Make sure an administrator who can sign in always remains | RR-authz-01 |
| 699 Keep people and their replies on the right feedback item | RR-spa-features-01, RR-spa-app-08, RR-spa-features-02 |
| 700 Keep what people typed and show the error when a save or load fails | RR-spa-core-01, RR-spa-features-03, RR-spa-features-09, RR-spa-features-11 |
| 701 Keep long Ask conversations working and never mix up agent results | RR-spa-app-02, RR-spa-app-05 |
| 702 Make Microsoft 365 sign-in work on a deployed app | RR-dev-cli-02, RR-dev-cli-09 |
| 703 Run the two tests that never run and give test hosts the app's own settings | RR-tests-01, RR-tests-03 |
| 684 (extended) | RR-payment-04 |
| 679 (extended) | RR-spa-features-14 |

RR-spa-core-06 stays dropped. Task 704, "Let an administrator lock and unlock an account", came from Steven at the same time and is not a finding of this review.

This task moved to in-progress on 2026-12-25. A review stays there until its recommendations are decided and turned into tasks.

## Review branch

The remote branch `task/663-repository-review-of-timewarp-architecture` was deleted on 2026-12-25 with Steven's approval. Its tip was `c2d447d9423cb86d8373670f2e4f8400d69b373f`, 172 commits that were not in master's history. All 176 of its files are on master, apart from the later lowercase renames and additions to this file.
