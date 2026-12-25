# Keep long Ask conversations working and never mix up agent results

## Description

An Ask conversation stops working once it is longer than the server accepts, and Retry cannot recover it. Separately, two agent actions that run at the same time can receive each other's result, or nothing.

Findings: RR-spa-app-02, RR-spa-app-05, from the repository review in task 663.

## Propagation

likely

## Evidence

The cited code was read on master on 2026-12-25. Nothing has been reproduced by running it.

- **Limit (app-02).** `complete-agent-chat-contracts.cs` accepts at most 40 turns, 16,000 characters per text or tool result, and 256,000 characters in total. `relay-chat-client.cs:104-114` always sends the whole conversation. The error does not say that a new conversation would help.
- **Mixed results (app-05).** `agent-call-outcome.cs` is one shared slot per session. `web-mcp-dispatcher.cs:252-254` and `catalog-agent-functions.cs:277-281` clear it, run the action, and then read it. A screenshot beside a feedback call can swap the two results. Two feedback calls alone cannot, because they already wait for each other.

Read first, in `kanban/in-progress/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/`: `rr-spa-app-02.md`, `rr-spa-app-05.md`. They correct the original claims and list the counterexamples already ruled out.

## Requirements

- Start by reproducing each finding with a failing test. If one does not reproduce, record why and change nothing for it.
- Shorten each text and tool result to its limit, then drop the oldest complete exchanges until the turn and total limits both hold. Count the instructions and tool declarations as well.
- Keep a tool call together with its result, and with the picture turn added for it.
- Tell the person when older parts of the conversation are no longer sent.
- Give each agent call its own result holder. An action started by a person's click must not touch it.

## Checklist

- [ ] Reproduce each finding and record the result.
- [ ] Test: a conversation over each limit passes through `RelayChatClient` and then the contract's validator.
- [ ] Test: the oldest exchange is dropped whole, and no tool result is left without its call.
- [ ] Test: a feedback call and a screenshot call overlap, and each gets its own result.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Session

- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)
