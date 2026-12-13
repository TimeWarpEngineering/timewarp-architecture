# Round 1 — general
**Date:** 2026-12-13
**Scope reviewed:** branch `task/575-007-mpp-machine-payment-protocol-discovery-and-402` vs `master`. MPP scheme, `evm` hash verification, payment gate, tip / metered / checkout wiring, OpenAPI discovery, and the recorded `## Results`.

## Summary

`TimeWarp.402` adds a method-neutral Machine Payment Protocol rail beside x402. Paid routes that already use the payment gate issue both challenges and accept either credential. The `evm` method checks a client-broadcast ERC-20 transfer with a fakeable receipt reader and spends each transaction hash once. `GET /openapi.json` is an alias of the existing OpenAPI document, and a transformer writes `x-payment-info` from the same options the 402 uses.

The implementer restatement matches the task. Two card-versus-draft choices (transfer value must equal `amount`; a block older than the challenge by more than 30 seconds is refused) are written in `## Results`, which is what the card asked for when a draft field differs. The recorded build, template smoke, and targeted tests cover the change. No product defect turned up.

One throwaway `net11.0` program checked two suspected defects and cleared both, so they are not findings. `CryptographicOperations.FixedTimeEquals` on spans of different lengths returns false, so a wrong-length challenge id is an invalid challenge rather than an exception. Assigning a null `amount` on a `JsonObject` serializes as `"amount": null`, which is what dynamic checkout discovery needs.

## Issues

None.
