# Round 1 — general
**Date:** 2026-12-14
**Scope reviewed:** branch `task/609-cap-lightning-invoice-creation-on-unpaid-402` vs merge-base `8de8f075` (product files and the task brief)

## Summary

`LightningInvoiceLimiter` is the registered `lightning` `IMppMethod` and limits only `IssueRequestAsync`: a process-wide `ConcurrencyLimiter` (queue limit 0) then a per-remote-IP sliding window, both skipped when `AbuseRateLimitOptions.Enabled` is false. A denial returns null, so `MppRail` still emits the x402 challenge and `evm` and omits `lightning`, and the skip log is Information with the reason only. The goal restatement matches the task. The recorded build and the four targeted test files cover the change. No issues.
