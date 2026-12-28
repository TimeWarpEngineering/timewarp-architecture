# Make the Entra tenant lookup by domain work

## Description

"Look up" on Admin, Authentication fails for every domain with "Unexpected
issuer. The discovery document for '…' did not contain an Entra tenant issuer."
Steven saw it on 2026-12-28 in the running development app, with a domain that
belongs to a real tenant.

The app asks Microsoft's v1 discovery address, which answers with a v1 issuer.
The parser accepts only the v2 issuer.

## Propagation

required

## Evidence (2026-12-28)

Both addresses were called with two real domains, and both gave the same result.

| Address | Issuer in the answer |
| --- | --- |
| `https://login.microsoftonline.com/{domain}/.well-known/openid-configuration` | `https://sts.windows.net/{tenant-id}/` |
| `https://login.microsoftonline.com/{domain}/v2.0/.well-known/openid-configuration` | `https://login.microsoftonline.com/{tenant-id}/v2.0` |

- `source/libraries/timewarp-identity/settings/entra-tenant-resolver.cs:140`
  uses the first address.
- `EntraIssuer.TryParse` accepts only the second issuer.
- `tests/libraries/timewarp-identity-tests/entra-tenant-resolver-tests.cs:109`
  expects the first address, while its fake reply has a v2 issuer. That pair
  does not exist at Microsoft, so the tests passed.

## Requirements

- Ask the v2 address. Keep `EntraIssuer` strict; do not accept the v1 issuer.
- The fake reply in the tests depends on the address it is asked at: the v1
  address answers with a v1 issuer, as Microsoft does. A resolver that asks the
  wrong address must fail a test.
- Confirm with one real lookup of `contoso.com` by hand and record the result.
  Automated tests do not call Microsoft.

## Checklist

- [x] Change the test fake first and see the lookup test fail
- [x] Use the v2 address
- [x] Correct the Design region, and `overview.md` if it names the address
- [x] Record the real lookup

## Out of scope

The layout of the page and where errors appear: task 714.

## Session

Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-28), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058
