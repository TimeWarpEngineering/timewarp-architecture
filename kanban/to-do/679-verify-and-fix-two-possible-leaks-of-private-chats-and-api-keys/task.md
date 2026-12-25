# Verify and fix two possible leaks of private chats and API keys

## Description

The review left two privacy findings unverified, because the reviewer corrected each claim and nobody checked the correction. Reproduce each one against current code, then fix what is confirmed.

1. **RR-authz-02:** when a user has saved their own chat key and it cannot be read, Ask may send their chat to the site's provider without telling them.
2. **RR-spa-core-03:** a screenshot taken while a pasted API key is shown may contain the key in readable form.

Findings: RR-authz-02, RR-spa-core-03, from the repository review in task 663 (candidate V).

## Propagation

required

## Evidence

The cited code was read on master at `201bac505` (2026-12-25), and the problem is still there.

Reading the code supports both claims. Neither has been reproduced by running it.

- Chat key: `UserChatTarget.ReadAsync` (`source/container-apps/web/features/agent-chat/user-chat-target-application.cs:252`) returns null for no row, an unreadable row, and a storage failure alike. `ChatTargetResolver.ResolveTargetAsync` (`source/container-apps/web/features/agent-chat/chat-target-resolver-application.cs:166-187`) treats null as "no key" and goes on to the site key when the mode is Allow.
- `GetStatusAsync` in the same file (`user-chat-target-application.cs:117-125`) already tells a missing row from an unreadable one.
- Screenshot: `source/container-apps/web/projects/web-spa/components/composites/ChatTargetEditor.razor:51-52` switches the field to plain text while the eye button is on. `source/container-apps/web/projects/web-spa/source/features/screenshot.ts:167` masks only password inputs and `data-no-capture`, and no component sets that attribute.
- Captures of that page come from Ask's camera, "Capture screenshot" in Ctrl-K, and an agent's screenshot call. The image can then go to the model or be attached to feedback.

Read first: `kanban/to-do/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/rr-authz-02.md`, `kanban/to-do/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/rr-spa-core-03.md`. Each gives the full reasoning and the counterexamples already ruled out.

## Requirements

Write a failing test for each finding first. If a finding does not reproduce, record why and make no change for it.

If RR-authz-02 is confirmed:
- The site key is used only when the user has no saved key.
- A saved key that cannot be read resolves to no target. The turn is refused and tells the user to replace the key on Profile.
- A storage failure is reported as the existing 503 `StorageFailed` problem, and the chat is not sent. `GetStatusAsync` reports it the same way, not as `NeedsReplacement`.
- The Off and Required modes and the host key keep their current behavior.

If RR-spa-core-03 is confirmed:
- The API key field in `ChatTargetEditor.razor` is always masked in a capture, whether the key is shown or hidden. `data-no-capture` on that `FluentTextInput` is the expected fix.
- Check the other fields that can show a secret in plain text, and mask them too.

## Checklist

- [ ] Resolver test: Allow mode, no host key, a readable site key, and a user row that is not a chat target. Expect no target and no call to the site provider.
- [ ] Resolver test: the user read fails with a storage error and the site read succeeds. Expect `StorageFailed` and no use of the site key.
- [ ] Browser test: paste a key, show it, capture the page, and assert that the field is masked in the PNG.
- [ ] Fix each confirmed finding, and record the verdict for both in the results.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

Use synthetic keys only. Never write a real key to a test, a log or a screenshot.

## Session

- Created: 3307270 (2026-12-25)
