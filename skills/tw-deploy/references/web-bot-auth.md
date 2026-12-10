# Web Bot Auth signing key

Outbound agent and webhook calls can sign with RFC 9421. The public key is `GET /.well-known/http-message-signatures-directory` (`application/http-message-signatures-directory+json`, one Ed25519 JWK, never the private `d` parameter). An HttpClient opts in with `.AddWebBotAuthSigning()`. The built-in service-discovery clients do not.

The private key is Ed25519. Never commit it and never put it in appsettings. Set exactly one of `PrivateKeyPem`, `PrivateKeyPemPath`, and `PrivateKeyJwk`. A second one fails startup.

Development, and the Testing host, generate an ephemeral in-memory key when none is set. That key changes every process start. It is not a stable production identity. Production with no key serves the directory as 503 and a signing handler throws before it sends. `AllowEphemeralKey` is the same ephemeral key outside Development and Testing. Leave it false in production.

```bash
openssl genpkey -algorithm ED25519 -out web-bot-auth.pem
dotnet user-secrets set "WebBotAuthOptions:PrivateKeyPem" "$(cat web-bot-auth.pem)" --project source/container-apps/web/projects/web-server/web-server.csproj
```

Production reads the environment, not user secrets: `WebBotAuthOptions__PrivateKeyPem` (the PEM text), `WebBotAuthOptions__PrivateKeyPemPath` (a file the process can read, such as a mounted secret), or `WebBotAuthOptions__PrivateKeyJwk` (a private JWK with `kty` OKP, `crv` Ed25519, `d`, and `x`).

`WebBotAuthOptions__KeyId` is optional. Empty uses the RFC 7638 thumbprint. Cloudflare looks the signature `keyid` up against the directory `kid`, so a custom id has to be that same string.

`WebBotAuthOptions__AgentOrigin` is the public https origin verifiers fetch, with no path (`https://app.example`). Set it in production. A verifier that requires https rejects an http origin. Background calls have no inbound request, so they need this value. Local http origins are accepted so a template run can sign.
