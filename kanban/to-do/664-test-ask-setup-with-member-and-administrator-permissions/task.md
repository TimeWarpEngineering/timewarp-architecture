# Test Ask setup with member and administrator permissions

## Description

The Architecture nightly times out in `CtrlK_Should_ShowAsk_And_TheKeyState` waiting for `[data-qa=AgentAskNotConfigured]` in the unconfigured case. The browser fixture supplies a synthetic authenticated principal, but it does not give that principal the `SettingsWrite` permission. Task 635 made the no-key setup instructions visible only to callers with that permission. An unassigned mock principal gets Member and should see the unavailable state without setup instructions.

[Upstream nightly run](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/51089278431)

## Propagation

likely

The fix changes a browser test shipped to generated apps. Port it where the shipped fixture still expects the administrator-only setup UI for a Member.

## Checklist

- [ ] Reproduce the nightly failure with the generated Web-enabled fixture and verify which response status, `Configured`, and `CanSetUp` values the mock principal receives.
- [ ] Exercise the unconfigured Member case and assert that the configuration probe returns `Configured=false` and `CanSetUp=false`. Verify that the Ask panel shows the unavailable message and does not show setup instructions.
- [ ] Exercise the unconfigured Administrator case with role assignment scoped to the test host. Assert `Configured=false` and `CanSetUp=true` and verify that the Ask panel shows the setup instructions.
- [ ] Keep the Ctrl+K, Ask, and configured fake-upstream coverage. Use synthetic identities and the existing fake upstream. No real keys, external provider requests, or changes to production permissions, authentication, or configuration.
- [ ] Run the targeted Playwright file and prove the regression test also passes on a generated default app using the template smoke workflow. Record the commands and results.
