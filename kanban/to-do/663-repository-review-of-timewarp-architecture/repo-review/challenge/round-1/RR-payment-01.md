# RR-payment-01 by grok-4.7 (reviewer-grok)

I'll judge only RR-payment-01 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding claims a standard x402 buyer cannot pay because required fields are missing. I'll read the cited payment code and check that claim against the protocol.

The accept type keeps `price` and leaves `amount` null on purpose. I'll check how offers are built and what x402 v2 actually requires.

RR-payment-01 Uphold

The eip155 accept is not a valid x402 v2 `PaymentRequirements` object, and a standard buyer stops before it can sign.

`PaymentChallengeBuilder.Build` writes one accept from `scheme`, `network`, `payTo`, `price`, `description`, `mimeType`, and `asset` (`payment-challenge-builder.cs:42-51`). `Amount`, `MaxTimeoutSeconds`, and `ExtraJsonObject` stay null. `Asset` is null on `PaymentOptions`, `TipOptions`, `MeteredCapabilityOptions`, and `CheckoutOptions`, and `WhenWritingNull` omits it. Tip, metered capability, and checkout all reach that builder through `PaymentGate`, and checkout’s price is a dollar string such as `$1.00` (`checkout-service-application.cs:193-196`). `PaymentGate` then sends that same `Accepts[0]` object to the facilitator as `paymentRequirements` (`payment-gate.cs:164-173`). No setting fills the missing fields. `PaymentAccept`’s Design region records the omission: the eip155 accept keeps `Price` and leaves `Amount` null.

x402 v2 requires `amount`, `asset`, `payTo`, and `maxTimeoutSeconds` on each accept. `price` is not a field. The default EVM method is `eip3009`, and that method requires `extra.name` and `extra.version` for the EIP-712 domain. `@x402/core` 2.35.0 `PaymentRequirementsV2Schema` makes `amount`, `asset`, and `maxTimeoutSeconds` mandatory. The client drops an accept whose `asset` is missing, which is the default here. `@x402/evm` 2.35.0 `signEIP3009Authorization` reads `amount` and `maxTimeoutSeconds` and throws when `extra.name` or `extra.version` is absent.

Setting `TIP_ASSET` does not repair the offer. Amount, timeout, and the token name and version are still absent, and the builder has nowhere to put them. The Lightning accept already sets `amount`, `asset`, `maxTimeoutSeconds`, and `extra`, and MPP builds its own charge request with `EvmNetworks.DefaultUsdc` and `EvmChargeMethod.ToBaseUnits`. Those paths stay payable. The fake facilitator in the tests returns a fixed answer and never reads the requirements, so it does not exercise this wire shape.

The remedy matches the code that already exists. Resolve Base USDC with `EvmNetworks.DefaultUsdc`, convert the dollar price with `ToBaseUnits` at 6 decimals, add the token name, version, and a timeout, and stop advertising `price`. A network with no known token is already the gate’s misconfiguration case, so it should answer 503. Making `Amount`, `Asset`, and `MaxTimeoutSeconds` required on `PaymentAccept` forces the next builder to fill them. The Lightning accept already does.

Status: complete
