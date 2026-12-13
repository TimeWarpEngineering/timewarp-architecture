# Round 1 — general
**Date:** 2026-12-13
**Scope reviewed:** branch `task/575-009-mpp-lightning-charge-method-with-own-alby-nwc` vs `master`. NWC client (`source/libraries/timewarp-402/nwc/`), lightning method and BOLT11 reader, MPP rail and payment gate seam, host options and discovery docs, and the recorded `## Results` / `### How to validate`.

## Summary

The change adds a receive-only NIP-47 client and an MPP `lightning` charge method on the existing rail. Each unpaid call that has an NWC connection and a sats price asks the wallet for a BOLT11 invoice, binds that request (including the payment hash) with the challenge HMAC, and pays the retry when `sha256(preimage)` matches, once per payment hash. A wallet failure leaves x402 and `evm` in place. The goal restatement matches the task. Crypto is checked against published NIP-44, NIP-04, and BIP-340 vectors, and the gate record covers build, the targeted tests, and template smoke. No issue filed.

## Issues

<!-- None. -->
