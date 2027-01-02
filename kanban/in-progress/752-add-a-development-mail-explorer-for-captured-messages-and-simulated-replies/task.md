# Add a development Mail Explorer for captured messages and simulated replies

## Description

Give a developer a browser-only mail demo in Developer → Mail Explorer. Today DevelopmentEmailSender logs a message and can write an .eml, yet an administrator who files feedback cannot see the result. Make it possible to inspect a real captured message, simulate a reply and follow the conversation without external delivery. Reuse TimeWarp.Mail and the 736 inbound work in C#. No required Mailpit container, SMTP service, external provider or new third-party dependency.

## Checklist

- [x] Add a discoverable Development-only page with Inbox, Outbox, conversation view and a clear empty state. Let an authorized operator start a private capture session in the browser and inspect new mail without terminal commands. Show when capture is off and how to enable it safely. Keep captured content private to the authorized demo context. Bound retention and provide a Clear action to remove demo data.
- [x] Capture actual Development sends through the existing sender, including Admin → Mail test and Feedback receipt, admin reply and notifying status change. Preserve log-only and pickup behavior when capture is off. Show sender, recipients, subject, time, message and thread headers, plain text, safe HTML preview, attachments and available outcome history. Do not infer delivery or manufacture missing events.
- [x] Provide local Compose and Simulate reply actions. Demonstrate a correlated round trip using an issued reply address and the real inbox and trust rules. Show which reply belongs to which message, the observable disposition and why. Keep synthetic demo effects isolated. An unverified sender, invalid token or duplicate must not gain authority or repeat a business action. Clearly label simulations and distinguish them from provider traffic.
- [x] Enforce Development and appropriate administrator/developer permissions on the server and navigation. Deny access in production and to unauthorized users, including direct requests and attachment access. Isolate data across users and tenants. Confine file access, block active HTML and remote loads, and prevent outbound delivery or forwarding from the simulator.
- [x] Verify capture, clear, replay, threading, invalid and duplicate inputs, isolation, safe rendering and production exclusion. Exercise actual browser flows on desktop and phone. Include UI evidence, generated-app smoke results and a short click-by-click demo in work.md. Explain any limitations when PostgreSQL or optional adapters are absent.

## Propagation

required

## Notes

Build this independently of 750. Keep Setup changes and Admin Mail configuration/feedback wording with 751. Record the Explorer route and capture behavior for that task. Verify the shared template can serve TimeWarp Factory (timewarp-factory), CrunchIt and TimeWarp Financial without overwriting instance-specific Developer navigation or requiring additional services. Document upgrade steps and leave those repositories and deployments untouched.

## Session

- Created: 01a2cf86-b9df-7081-8162-2f6af60501ff (2027-01-02)
