# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: af5b0e2832bbe229bb17e7b1c4242651a8639abf..be35999edf6a02a69cae5fa1ae6d0218891982fa
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/container-apps/grpc/features/superhero/superhero/superhero-response-contracts.cs:18

Opportunity (deletion). The private wire List, the lazy wrapping getter and the copying init accessor were not needed, and the Design region's reason for them was false. Fixed in 498043571: the contract is one `[ProtoMember(1, Name = "Superheros")]` Collection property initialized with `= []`. The Design region and the work.md Results sentence now say the initializer keeps an absent field empty. The existing wire test covers equal bytes, cross-read and the empty case, and Results records it passing after the fix.

### M2 — Severity: nit — Status: fixed

- Location: source/container-apps/grpc/features/superhero/superhero/superhero-response-contracts.cs:18

Opportunity (naming). The private field `superheroList` was camelCase, but class-scope members are PascalCase here. Fixed in 498043571: the M1 fix deleted the field.

## Reviewer notes

Reviewed the delta af5b0e283..be35999ed. The only product change is superhero-response-contracts.cs; the rest is kanban records.

The contract is now a single required, init-only Collection property with an empty initializer, still on ProtoMember 1 named Superheros, so the field number and proto name are unchanged. The server builds a Collection and assigns it. The client passes the property to AddRange. Both still fit the type. The Design region matches the code and states the correct reason for the initializer.

The wire test was not changed or weakened. It compares bytes with a List-shaped twin, reads across both ways, and checks that an empty batch deserializes to count 0, which is the case the initializer exists for.

Results records a post-fix build with 0 warnings, a passing wire test and a clean audit. Template smoke was recorded before the fix only; that is not a finding for a one-property change the build compiles, and PR CI runs the default smoke. M1 and M2 are fixed and there are no new findings.
