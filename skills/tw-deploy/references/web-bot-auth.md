# Web Bot Auth signing key

Outbound agent and webhook calls can sign with RFC 9421. The public key is `GET /.well-known/http-message-signatures-directory` (`application/http-message-signatures-directory+json`, one Ed25519 JWK, never the private `d` parameter). An HttpClient opts in with `.AddWebBotAuthSigning()`. The built-in service-discovery clients do not.

The private key is Ed25519. Never commit it and never put it in appsettings. Set exactly one of `PrivateKeyPem`, `PrivateKeyPemPath`, and `PrivateKeyJwk`. A second one fails startup.

Development, and the Testing host, generate an ephemeral in-memory key when none is set. That key changes every process start. It is not a stable production identity. Production with no key serves the directory as 503 and a signing handler throws before it sends. `AllowEphemeralKey` is the same ephemeral key outside Development and Testing. Leave it false in production.

```bash
openssl genpkey -algorithm ED25519 -out web-bot-auth.pem
dotnet user-secrets set "WebBotAuthOptions:PrivateKeyPem" "$(cat web-bot-auth.pem)" --project source/container-apps/web/projects/web-server/web-server.csproj
```

Production reads the environment, not user secrets: `WebBotAuthOptions__PrivateKeyPem` (the PEM text), `WebBotAuthOptions__PrivateKeyPemPath` (a file the process can read, such as a mounted secret), or `WebBotAuthOptions__PrivateKeyJwk` (a private JWK with `kty` OKP, `crv` Ed25519, `d`, and `x`).

The key id is always the RFC 7638 thumbprint of the public key, in the directory `kid` and in the signature `keyid`. It is not configurable: the Web Bot Auth profile defines it that way and a verifier may recompute it.

`WebBotAuthOptions__AgentOrigin` is the public https origin verifiers fetch, with no path (`https://app.example`). Set it in production, or set `SiteMetadata__BaseUrl`, which is used when `AgentOrigin` is empty. Outside Development and Testing a signing handler with neither throws before it sends. It does not fall back to the inbound `Host`, which a client can forge. A verifier that requires https rejects an http origin. Local http origins are accepted so a template run can sign.

The directory response is signed over the authority the verifier requested (the forwarded host behind the ingress), so `AgentOrigin` and `SiteMetadata__BaseUrl` can be different hosts.
