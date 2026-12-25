# x402 tip jar on Base Sepolia

Maintainer guide for paying the template's voluntary tip jar (`/api/tip`) end to end on the
Base Sepolia testnet. Generated apps do not ship a `documentation/` tree; the rules this guide
relies on live in the Design regions it names. The tip jar was ported from timewarp-software in
task 104-009; Lightning over x402 and the Bazaar extension came in task 309.

## What answers what

| Request | Response |
|---------|----------|
| Tips off (`TipOptions:Enabled` not `true`) | `503`, `error: tips_disabled`. Never a 402. |
| Tips on, config invalid (bad `PayTo`, no facilitator) | `503`, `error: payment_misconfigured`. |
| Tips on, no payment | `402` with `PAYMENT-REQUIRED` (base64 JSON, x402 v2). |
| Retry with a valid `PAYMENT-SIGNATURE` | `200` thank-you with `PAYMENT-RESPONSE`. |
| Retry the facilitator or wallet refuses | `402`, a fresh challenge, and `reason`. |
| Free routes (`/`, `/llms.txt`, `/auth.md`, `/api/health`) | Never 402. |

`/api` (exact) is a discovery alias for `/api/tip`.

## 1. Configure the tip for Sepolia

The defaults in `appsettings.json` already name Base Sepolia (`eip155:84532`), `$0.10`, and the
public testnet facilitator `https://x402.org/facilitator`, which needs no key. Turn the tip on
and give it your receive address. It is a public address; never put a private key here.

```bash
cd source/container-apps/web/projects/web-server
dotnet user-secrets set "TipOptions:Enabled" "true"
dotnet user-secrets set "TipOptions:PayTo" "0xYourBaseSepoliaReceiveAddress"
```

The software tip jar's environment names work too (`TipEnvironment`): `TIP_ENABLED=true`
(exactly `true`), `TIP_PAY_TO`, `TIP_NETWORK`, `TIP_PRICE`, `TIP_FACILITATOR_URL`, `TIP_ASSET`.
Mainnet (`eip155:8453`) requires `CDP_API_KEY_ID` and `CDP_API_KEY_SECRET` for the Coinbase CDP
facilitator; without them the tip is `503`, not `402`.

Start the app with `dev run` and note the web-server's HTTPS URL from the Aspire dashboard.

## 2. See the challenge

```bash
curl -si https://localhost:<port>/api/tip
```

Expect `HTTP/1.1 402` and a `PAYMENT-REQUIRED` header. Decode it:

```bash
curl -s -D - -o /dev/null https://localhost:<port>/api/tip \
  | awk -F': ' 'tolower($1)=="payment-required"{print $2}' | tr -d '\r' | base64 -d | jq .
```

You should see:

- `accepts[0]`: `scheme: exact`, `network: eip155:84532`, your `payTo`, `price: $0.10`.
- `resource.url`: the absolute URL of `/api/tip` on this host.
- `extensions.bazaar`: the Bazaar discovery declaration (`info.input` with `type: http` and the
  request's method, `info.output.example` with the thank-you body, and its JSON `schema`).
  A buyer echoes it into its payment payload, and a Bazaar-aware facilitator (CDP) catalogs the
  tip from that settled payment.

## 3. Pay with USDC on Sepolia

1. Fund a buyer wallet with Base Sepolia ETH (gas) and Sepolia USDC
   (`0x036CbD53842c5426634e7929541eC2318f3dCF7e`, from the Circle testnet faucet).
2. Use an x402 v2 buyer. The reference is timewarp-software `tools/tip-buyer/buy-tip.mjs`
   (`@x402/fetch` with `ExactEvmScheme`); point it at `https://localhost:<port>/api/tip` and give
   it the buyer key through its environment, never on the command line.
3. The buyer reads the 402, signs an EIP-3009 authorization for `accepts[0]`, and retries with
   `PAYMENT-SIGNATURE`. The server sends it to the facilitator, which verifies and settles.
4. Expect `200` with `{ "message": "Thank you for supporting TimeWarp Engineering.",
   "amount": "$0.10", "network": "eip155:84532", "tip": true }` and a `PAYMENT-RESPONSE` header
   whose decoded `transaction` is the Sepolia transaction hash. Look it up on
   `https://sepolia.basescan.org/tx/<hash>`.

## 4. Optional: Lightning over x402

Lightning is not on Sepolia; it settles on Bitcoin's Lightning network (mainnet by default, or
signet or regtest with a matching wallet). Create an Alby Hub connection with **only**
`make_invoice` and `lookup_invoice` permissions and a zero budget, so its secret cannot spend,
then:

```bash
dotnet user-secrets set "TipOptions:LightningSettings:NwcConnection" "nostr+walletconnect://..."
dotnet user-secrets set "TipOptions:LightningSettings:PriceSats" "100"
dotnet user-secrets set "TipOptions:LightningSettings:LightningAddress" "tip@example.com"
```

(`TIP_NWC_URL` and `TIP_LIGHTNING_SATS` are the software names.) The 402 now also carries
`accepts[1]`: `network: bip122:000000000019d6689c085ae165831e93`, `amount` in millisatoshis,
`asset: BTC`, and a fresh BOLT11 in `extra.invoice`. Pay the invoice from any Lightning wallet,
then retry within `maxTimeoutSeconds` with:

```json
{ "x402Version": 2, "accepted": <accepts[1] as received>, "payload": { "invoice": "lnbc..." } }
```

base64-encoded in `PAYMENT-SIGNATURE`. The server looks the invoice up on its own wallet
(`lookup_invoice`); the 200 thank-you reports `"<sats> sats"` on the `bip122` network, and the
same invoice never pays twice (it shares the MPP lightning consume-once key). Retrying before
paying answers `402` with `reason: payment_not_received`.

The MPP rails (`TipOptions:MppSettings`, `WWW-Authenticate: Payment`) are a separate switch; see
the Design region of `submit-tip-handler-application.cs`.

## Paying with MPP EVM

**Do not transfer funds first.** A transaction hash, an exchange withdrawal, a transfer
from someone else's wallet or a contract-wallet signature cannot claim this payment.
A transfer you send manually can leave you without the purchase or credit.

On Base Sepolia, use a wallet you control and an MPP client supporting the `evm`
`authorization` credential (for example [mppx](https://mpp.dev/blog/evm-x402-support)).
Request the resource, check the site, native USDC amount, recipient and expiry, then sign
the EIP-3009 authorization for that challenge. The client retries with `Payment` in
`Authorization` for tips or `Payment-Authorization` for metered calls and checkout.
The facilitator submits the transfer. Expect a `Payment-Receipt` on success. If the RPC
is still catching up, retry the same credential before expiry. If settlement is uncertain,
check the chain before signing again. The server keeps the pending transaction hash only
in memory on the replica that submitted it.

The operator enables the method with the payment section's `MppSettings:RpcUri`.
Only `eip155:84532` with native USDC is supported. An override such as
`TIP_NETWORK=eip155:8453` fails startup while the RPC setting is present.

## Where the rules live

- 402/503 policy and rail order: `source/libraries/timewarp-402/gate/payment-gate.cs`.
- Lightning over x402: `source/libraries/timewarp-402/lightning/lightning-exact-scheme.cs`.
- Bazaar shape: `source/libraries/timewarp-402/protocol/bazaar-discovery.cs`.
- Tip host mapping: `source/container-apps/web/features/tip/submit-tip/submit-tip-handler-application.cs`.
