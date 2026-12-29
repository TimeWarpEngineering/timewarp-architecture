# Keep every passkey working when a site changes its address

## Description

An app must be able to move to a new subdomain, or to a completely new domain, and every
existing passkey must still sign in there. Users do nothing: no new passkey, no email, no
other personal information. An account can consist of one passkey and nothing else, so a
rename must not cost that person the account.

Today it does. A passkey is tied to the exact host it was made on:

- `WebAuthnRelyingPartySelection.Select` uses the request's host as the passkey's domain
  (the RP ID) and refuses a host that is not itself in `WebAuthnOptions:AllowedRpIds`.
- With `AllowedOrigins` empty, `WebAuthnOrigin.IsAllowed` accepts only an origin whose host
  equals the RP ID.
- `passkey-rp-host` is one value for two things: the public host with its certificate, and
  the RP ID.

The idea of this card: **the RP ID is a permanent name that is chosen once and never changes.
The site's address can change.** Both cases then need no work from users:

| Move | What makes it work |
|---|---|
| `app.example.com` to `portal.example.com` | The RP ID is `example.com`, which every subdomain may use |
| `example.com` to `new-name.com` | The RP ID stays `example.com`. `https://example.com/.well-known/webauthn` lists the new origin (Related Origin Requests) |

## Propagation

likely

## Requirements

- **RP ID apart from the host.** An operator can set the RP ID separately from the public
  host. When it is not set, a host is its own RP ID, exactly as today.
- **One RP ID per public host.** A sign-in request can name only one RP ID, so passkeys made
  under two RP IDs cannot be offered together. New passkeys made after a rename use the same
  permanent RP ID as the old ones.
- **Existing deployments lose nothing.** An app whose passkeys were made for `app.example.com`
  keeps that as its RP ID and lists its later addresses as related origins. Never change the
  RP ID of a running app automatically. The guide says that changing it orphans the existing
  passkeys.
- **Exact list of our own origins.** The server accepts a signature only from a listed origin,
  old or new, and refuses every other one, including other subdomains of the RP ID's domain:
  those may be run by someone else. Partition the origins by RP ID. The Design region of
  `WebAuthnOptions` explains why today's flat `AllowedOrigins` list is not enough for this.
- **The challenge, one-time use, RP ID hash and signature checks stay as they are.**
- **`/.well-known/webauthn`.** The app serves it, generated from the same configured origins,
  when the request's host is the RP ID. The browser fetches it from the RP ID's own host. When
  something else serves that host (a marketing site at the bare domain), the operator has to
  publish the file there, so print or document its exact content.
- **Refuse a bad RP ID at startup and before a deploy:** one that is neither the host, a parent
  of it, nor covered by related origins, and a public suffix such as `com` or a cloud
  provider's shared domain.
- **Browsers without Related Origin Requests.** Chrome and Edge have it since 128 and Safari
  since 18. Firefox did not have it in January 2026; check again. There, on a new domain, show
  a message that names the old address to sign in at instead of a raw browser error. The old
  address keeps serving sign-in, so no Firefox user is locked out. Changing only the subdomain
  works in every browser.

## Checklist

- [x] Setting for the RP ID apart from the host, its validator, and the origins per RP ID
- [x] `WebAuthnRelyingPartySelection` maps a host to its RP ID and origins
- [x] Serve `/.well-known/webauthn`
- [x] AppHost parameter and `dev deploy` for Azure Container Apps, compose and Kubernetes; `passkey-rp-host` keeps its present meaning when the new parameter is not set
- [x] Clear message on a browser that refuses the old passkey on the new domain
- [x] Update `skills/tw-deploy/references/passkey-hosts.md`: choosing the permanent RP ID before the first user signs up, moving to a new subdomain, moving to a new domain, and that the old domain must stay registered and keep serving the file. Rewrite "Move a live app", which now tells the operator to create a new account
- [x] Update the Design regions that say a passkey is bound to the exact host

### Tests

- [x] A passkey made on one subdomain signs in on another under a parent RP ID
- [x] A passkey made on the old domain signs in on the new one, to the same account
- [x] An unlisted origin is refused, both a foreign one and a sibling subdomain, for sign-in and for registration
- [x] An origin listed for one RP ID is refused for another
- [x] With the new setting absent, today's behaviour is unchanged, `localhost` included
- [x] One real browser run of a move to another domain, with a virtual authenticator and two local host names over https

## Notes

- The library check (`TimeWarp.Identity`, `WebAuthnOrigin.IsAllowed`) already takes an explicit
  origin list. Most of the work is in the web slice and in deploy.
- [Related Origin Requests guide](https://web.dev/articles/webauthn-related-origin-requests)
- [Why a rename without this is painful: X and `twitter.com`, October 2025](https://techcrunch.com/2025/10/27/psa-re-register-your-hardware-2fa-key-for-x-before-nov-10-to-avoid-getting-locked-out)

## Out of scope

- Any recovery that needs an email address, a phone number or other personal information. An
  account needs none by design.
- An old domain that its owner no longer controls. Its passkeys cannot be moved by anyone.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-29), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058
