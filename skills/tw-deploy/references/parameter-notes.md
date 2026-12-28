# Parameter notes per concern

Details for the parameters and secrets in `tw-deploy` **Secrets and parameters**. The table of
where each target keeps parameter values stays in the skill.

- Non-secret deploy configuration that names the app is committed in the AppHost `appsettings.json`
  `Parameters` section (see `tw-deploy` **Deploying**). Per-machine values and secrets go in AppHost user secrets
  `Parameters:<name>` or `Parameters__<name>` environment variables, which override the committed
  value. `dev deploy` refuses until the target's required ones resolve and forwards them to Aspire;
  interactive `aspire deploy` prompts for any other unset parameter.
- Parameters such as `ingress-class`, `postgres-storage-capacity` and `helm-chart-version` are
  baked into the chart at publish time; change them by re-publishing, not `helm --set`.
- Under a plain `helm install` (no `aspire deploy`), the Postgres password appears under two keys
  — `secrets.postgres.postgres_password` and `secrets.web_server.postgres_password` — and both must
  carry the same value. `aspire deploy` fills both from the one parameter.
- Entra settings (`entra-tenant-id`, `entra-client-id`, `entra-client-secret`,
  `entra-public-origin`) are parameters. A non-empty `entra-client-id` wires Microsoft 365
  sign-in, which is then offered by default; an administrator turns it off on
  `/Admin/Authentication`. Passkey is always available, so a passkey-only deployment needs
  none of the Entra parameters. Set the client id, tenant id (default `organizations`) and
  public origin in the AppHost `appsettings.json` under `Parameters` or in AppHost user secrets.
  Store `Parameters:entra-client-secret` in AppHost user secrets. On every target, `dev deploy`
  forwards all four user secrets to publish and deploy unless a corresponding
  `Parameters__<name>` environment variable takes precedence. Files-only publish needs no
  credential. With a client id set, `dev deploy` refuses a missing or `unused` secret and
  names `Parameters:entra-client-secret`.
- **MPP EVM payments.** Set `MppSettings__RpcUri` only for Base Sepolia
  (`Network=eip155:84532`) with native USDC and six decimals. Check `TIP_NETWORK` too.
  A different network fails startup even in Development. Clear the RPC setting before
  switching networks. Tips, metered calls and checkout require an x402 exact facilitator
  that can verify and submit EIP-3009 authorizations and a read-only RPC for that chain.
  Tell buyers to sign the offered authorization in their own wallet. Manual transfers,
  exchange withdrawals, contract signatures and unsigned transaction hashes cannot pay.
- **MPP challenge secret (`Mpp__ChallengeSecret`).** Required when MPP is on: any payment
  surface (`TipOptions`, `MeteredCapabilityOptions`, `CheckoutOptions`) with an
  `MppSettings__RpcUri` or an `MppSettings__LightningSettings__NwcConnection`. It is the HMAC key
  that binds every MPP challenge id, so every replica must carry the same value, or a challenge
  issued by one replica fails on another. Generate at least 32 random bytes (for example
  `openssl rand -base64 48`) and set it as a secret on web-server, never in appsettings. Outside
  Development, web-server refuses to start when MPP is on and the key is missing, and in every
  environment when it is shorter than 32 bytes; the message names `Mpp:ChallengeSecret`.
  Development without it uses a random per-process key.
- **Payment state with postgres.** With postgres on and a connection string set, the spent MPP
  references (`payments.consumed_payment_references`) and prepaid credits
  (`payments.credit_balances`, `payments.credit_receipts`) live in Postgres, so a payment is spent
  once across every replica and paid credits survive a restart or scale-in. Without postgres, or
  with no connection string, both are in process memory: run one replica, and a restart loses
  unspent credits.
