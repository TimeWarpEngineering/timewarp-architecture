# Types with no outside caller are internal: finish the CA1515 clean-up

## Description

### Summary
Make every application type that has no outside caller internal, and replace the tree-wide
CA1515 opt-outs with the few narrow ones that are needed.

### Why
Steven 2026-12-02: "if a class has no consumer shouldn't it be internal?" A type marked
`public` should mean another assembly or a framework uses it. CA1515 ("consider making
public types internal") is on at the root and silenced for whole trees. Task 563 (done)
measured it with the opt-outs lifted: 1,438 reports. Its per-project table is in
`kanban/done/563-types-with-no-outside-caller-are-internal-narrow-the-ca1515-opt-outs/task.md`.
CA1515 applies to applications only, so every class library reports 0.

### Children
- 565-001 Small hosts are CA1515-clean, and the container-apps opt-out names only web-spa and web-server
- 565-002 web-server is CA1515-clean
- 565-003 web-spa is CA1515-clean
- 565-004 Test projects: prove whether Jaribu discovers internal test classes, then act on it

### Measured (task 563)
| Group | Reports |
|-------|--------:|
| Test projects | 827 |
| web-spa | 539 (36 on `.razor.cs` component partials) |
| web-server | 54 |
| api-server 5, grpc-server 5, yarp 2, dev-cli 6 | 18 |

## Checklist

- [ ] 565-001 done
- [ ] 565-002 done
- [ ] 565-003 done
- [ ] 565-004 done

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-03)
