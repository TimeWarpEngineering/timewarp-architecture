# Guide administrators through setup of a new site

## Description

An administrator spinning up a new site needs to know what to do next, why each decision matters and how to verify it. Replace the flat list at /Admin/Setup with a guided, resumable walkthrough. This request supersedes the checklist-only direction in 615. Preserve the working checks and admin editors from 554, 615, 635 and 667.

## Checklist

- [x] Make Setup easy to find after the first administrator signs in and on later visits. Show the site name, progress, current step, remaining required actions and a clear primary action. Reopening a configured instance should show its actual state. Keep task 746's login and account naming work separate.
- [x] Walk through administrator readiness, site identity and branding, access and registration (passkeys and Microsoft 365), email delivery, the AI assistant, organizations and directory sync where available, then a review with Finish. Explain each choice in plain language. Adapt to the features actually present in the generated app. Provide concrete guidance for deployment-owned settings.
- [x] Extend the server's setup catalog so a feature can contribute a stable step, applicability, current state, required decisions and links. Reuse existing settings, checks and permissions. Include a basic email step linking authorized users to /Admin/Mail. Task 751 owns provider configuration, test outcomes and the connection to Mail Explorer. This walkthrough must function before 751 or 752 lands.
- [x] Provide Back, Next, Skip for optional decisions, and Test where supported. Preserve progress across reloads, signing back in and visits to existing editors. Return to the right step, recompute readiness after changes and reopen affected items on drift. Keep completed steps reviewable. Handle unsaved edits and failed saves.
- [x] Preserve existing acknowledgements only while their condition holds. Name the actual consequence of each control, including disabling AI. Never silently change a setting on navigation or mark a required failure complete. Retain settings.write and each destination's server-side authorization.
- [x] Verify fresh and existing sites, optional features absent, skip/resume, stale settings, required failures, non-admin denial and successful completion. Exercise the browser flow on desktop and phone, keyboard navigation and focus. Supply the required UI evidence and generated-app smoke results in work.md.

## Propagation

required

## Notes

Implement once in TimeWarp Architecture. Include TimeWarp Factory (timewarp-factory), CrunchIt and TimeWarp Financial in upgrade checks and handoff. Verify the generated app keeps its own branding, navigation, existing decisions and local features. Record any sync steps for existing instances. Leave downstream repositories and deployments untouched.

## Session

- Created: 01a2cf86-b9df-7081-8162-2f6af60501ff (2027-01-02)
