# Verify fresh Entra provisioning on the next generated app

## Description

Verify live browser provisioning of a new Microsoft Entra registration during the next real Architecture-generated app onboarding. Task 666 provides the provisioning service and task 667 provides the browser flow. The existing development app upgrade has its own proof in task 667.

## Depends on

- 667

## Blocker

Live verification waits for the next real generated app and its authorized administrator to begin Entra onboarding.

## Checklist

- [ ] Onboard the next actual generated app using its authorized tenant and independently approved provisioning client. Start from an app with no target registration and create the intended shared multitenant registration from the browser Setup flow. Record the readback, activation and confirmation using sanitized evidence.
- [ ] Verify intended organizations can sign in, a third tenant is refused, issuer validation remains on and the passkey administrator recovery path still works. Use the registration intended for that app and preserve it.

## Session

- Created: 01a29d03-a75a-73a3-a16f-0388dc056867 (2026-12-23)
