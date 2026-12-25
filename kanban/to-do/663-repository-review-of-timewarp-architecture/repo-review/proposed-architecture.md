# Proposed architecture

- Written by: claude-opus-5-6 / e8c86670-2505-4b6f-ba56-5a26161904e1, 2026-12-25
- Compared with: the observed diagram in `architecture.md`
- Based on: accepted and revised findings only. Tasks are in `recommendations.md`.

## Project references: no change proposed

The project graph has no cycle and no forbidden edge, and `architecture-conformance-tests` already refuses any edge its model does not name.
No accepted finding asks for a project to be added, removed, or split. The observed diagram stays the target.

## What changes: rules and data that get one owner

Several accepted findings come from one rule or result being kept in two places. The diagram shows only those changes. Every arrow follows a
project reference that already exists.

**Proposed.** Boxes are projects, and the text in each box is what it would own.

```mermaid
flowchart TD
  spa["web-spa<br/>sign-in page"]
  server["web-server<br/>its extra refused return paths"]
  contracts["web-contracts<br/>one return address check (T17)<br/>one free-text rule (T25)"]
  app["web-application<br/>one effective-roles function (T15)"]
  infra["web-infrastructure<br/>one save helper for all Postgres stores (T3, T4)<br/>spent reference and credit in one transaction (T10)"]
  identity["timewarp-identity<br/>one base64url decoder (T16)"]
  testing["timewarp-testing<br/>one case list per store (T2)"]
  infratests["web-infrastructure-tests<br/>Postgres run of each list (T2)"]

  spa --> contracts
  server --> contracts
  server --> infra
  infra --> app
  app --> contracts
  app --> identity
  infra --> identity
  infratests --> infra
  infratests --> testing
```

| Change | Today | Task | Finding |
|--------|-------|------|---------|
| Return address check | copied in the server and the sign-in page | T17 | RR-identity-03 |
| Free-text rule | missing from each contract | T25 | RR-x-06 |
| Effective roles | written in the resolver and in the lockout check | T15 | RR-authz-09 |
| Saves after a retry or from an old copy | each store decides alone, and most get one case wrong | T3, T4 | RR-slices-02, RR-x-02, RR-authz-03, RR-slices-03 |
| Settling and crediting | two separate steps | T10 | RR-payment-02 |
| Base64url decoding | three copies | T16 | RR-identity-14 |
| Store tests | only the account store shares its cases | T2 | RR-tests-07 |

The findings do not name a project for the return address check, the free-text rule, or the save helper. The places shown are this review's
suggestion: the lowest project that all current users already reference. The implementer may choose better.

## Changes inside one project

- **aspire-app-host:** `WebServerResource` reads the passkey domain, and the ingress adds only its own host name (T22, RR-hosts-03).
- **web-server:** each payment surface gets a client for its own facilitator (T8, RR-payment-03).
- **web-spa:** the conversation credential goes away, and the live permission checks stay as the only gate (T35, RR-spa-app-07).
- **foundation-infrastructure and foundation-application:** `DateTimeService` and `IDateTimeService` go away (T27, RR-hosts-04).

## Left out on purpose

- **Unverified ideas.** One result per SPA action (RR-x-01), limits declared on each route (RR-x-03), and one route token parser
  (RR-analyzers-03) would each change ownership. Their corrected claims have not been checked.
- **The settings split.** RR-slices-11 is an open choice, and keeping one row is recommended.
- **Unstated layer rules.** Gaps G1 to G5 in `architecture.md` are open questions about intent, not findings, so they have no task. The
  existing model already refuses new edges.

Status: complete
