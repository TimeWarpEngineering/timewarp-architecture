## Goal (implementer restatement)

Footer links that an administrator manages, starting with the socials
The footer shows the render mode, page links such as Feedback and Site map, and the version. It has no link to where people can find the company. Add a row of icon links to the footer, and an admin page where an administrator adds, changes, orders and removes them.

Apps made from this template are not TimeWarp. The links are stored with the site settings, so each app has its own, and nobody edits code or configuration to change them.

### The links a new app starts with

Six entries in this order, all with an empty address: GitHub, X, Discord, LinkedIn, YouTube, Email.

An entry with an empty address is a placeholder. The admin page shows it, the footer does not. Filling in the address makes the icon appear.
- Store an ordered list of footer links with the site settings. Each has a name, an address and an icon. Add the migration, and give an existing database the six placeholders too.
- Add a command that saves the list, with the same write permission and the same version check as the other site settings.
- Refuse bad input on the server: a missing name, an address that is not empty, `https` or `mailto:`, an unknown icon, and a list or a text that is too long.
- Add a public read that returns only the links with an address, in order.
- Add the admin page: add, change, move up and down, and remove a link. Choose the icon from a short fixed list, with a plain link icon for anything else. Show which entries are placeholders.
- Show the links as icons in the footer. When there are none, show nothing, not an empty group. A saved change shows without a new deployment.
- Give each link an accessible name and a tooltip, a visible focus ring, and enough contrast in the light and the dark theme.
- Add tests: order, placeholders, no links, refused input, a caller without the permission, and the public read showing nothing but the shown links.
- Look at the footer and the admin page on a phone width and on a desktop, in both themes. The existing tests for the narrow layout, the render mode and the site map must still pass.
- Write in the results that TimeWarp's own addresses still have to be entered on the admin page of arch.timewarp.work after the deployment.

### TimeWarp's own addresses

For the administrator to enter. Do not put them in the template's code.

- GitHub: `https://github.com/TimeWarpEngineering`
- X: `https://x.com/StevenTCramer`
- Discord: the website uses two different invites, `https://discord.gg/7F4bS2T` and `https://discord.gg/A55JARGKKP`. Use one that still works and does not expire.
- LinkedIn, YouTube and email: not known yet, so they stay placeholders.

### Constraints

- Keep Feedback, Site map, the render mode icon and the version as they are.
- The links are plain links. Load no script, picture or font from a social network.
- Task 707 removes `timewarp-heroicons`. It does not touch `timewarp-simple-icons`.

## Session

- 2026-12-28 — Fix pass 4 investigated both failed jobs in [CI run 52208852930](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/52208852930).

- 2026-12-28 — Round 2 fixes M3, M5 and M9 cover dropped connections, rendering every named icon and the public JSON field names.

- 2026-12-28 — Round 1 fixes M1–M8. Verify signed-out startup, reset and failure handling, narrow layout, icon choices, row validation, editor alignment and design notes.

- 2026-12-28 — Implemented task 708 in the claimed worktree. Used the settings singleton and a public projection independent of the protected read.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-28T01:42:26Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 1bba60fc-d9b1-43b6-85f1-4413fd0d4670, max-turns 200, artifacts verdict.json — 2026-12-28T01:46:30Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T02:04:25Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T02:19:02Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T02:56:00Z

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7, M8
- Round 2: Blocked — open M3, M5, M9
- Round 3: Done
- Round 4: Done
## Notes

Steven asked for this task on 2026-12-26. He named GitHub, X, Discord and probably email, said placeholders are fine, and left the rest of the set to the agent. LinkedIn and YouTube were added as the usual ones for a software company. He then asked for the links to be managed on the admin page.

The editor accepts up to 12 links, names of up to 64 characters and addresses of up to 2,048 characters. The seventh icon, Link, is the generic option. The migration's JSON default comes from the same placeholders as a new site.

## Results

Administrators can add, edit, reorder and remove footer links at /Admin/FooterLinks. The settings write checks permission and version. Signed-out and signed-in visitors see only populated entries, using local icons with accessible names, tooltips and keyboard focus rings. The shell loads links at startup and after principal changes or a store reset. A failed read keeps the current icons without interrupting navigation. Validation identifies the row and field. New and existing sites start with six hidden placeholders. After deployment an administrator still needs to enter TimeWarp's own addresses on [arch.timewarp.work](https://arch.timewarp.work/Admin/FooterLinks), confirm a permanent Discord invite and leave unknown addresses blank.

### Review disposition

- Outcome: clean. Four rounds by the `general` reviewer, with no open or `wontfix` findings. Round 4 covered the two test fixes for the red CI run and raised nothing new.
- Final counts: 4 bugs fixed (M1, M2, M3, M9), 3 suggestions fixed (M4, M5, M6) and 2 nits fixed (M7, M8).
- Records: `review/review-framework.md`, and `merged.md` and `verdict.json` in each `review/round-N/`.

### How to validate

#### CI fixes for PR #915

No product change: The deployment test now escapes JSON braces for EF composite formatting on both script executions. The private constructor assertion includes `footerLinks` before `version`, matching the generated SiteSettings model.

- Smoke — Apply the idempotent deployment script to a fresh PostgreSQL database twice and inspect the generated SiteSettings constructor.
- Expect — All migrations apply, the role count stays unchanged on replay, and the single private constructor includes the ordered footer links.
- `./bin/dev build` passed with zero warnings and zero errors.
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/ef-pending-migrations-probe-tests.cs tests/libraries/timewarp-identity-tests/site-settings-model-definition-tests.cs --no-build` passed all three class filters. Both files are project-backed and have no standalone runfile guard.
  - `ef-pending-migrations-probe-tests.cs` passed all five tests, including fresh deployment and replay.
  - `site-settings-model-definition-tests.cs` passed both tests, including the private constructor signature.
- `ganda repo audit --fix` passed 50 checks with zero failures and one written-paths warning for 43 unmatched paths.

#### Round 2 fixes

- Smoke — Read `api/settings/footer-links` anonymously with populated links, then interrupt the connection during a refresh. Run the signed-out narrow shell case with every named icon.
- Expect — Each entry has exactly `name`, `address` and `footerIcon`. The previous links remain visible without a message bar on connection failure. Every icon has a visible SVG.
- `./bin/dev db add-migration FooterLinks` regenerated the unreleased migration, designer and snapshot with the storage field `FooterIcon`.
- `./bin/dev build` passed with zero warnings and errors after fixing two IDE2003 blank lines.
- `./bin/dev test --no-build` ran all three files together through project class filters. None is a standalone runfile.
  - `footer-links-endpoint-tests.cs` passed all 20 settings tests including exact anonymous JSON names.
  - `assistant-identity-tests.cs` passed all 11 state tests including a thrown HttpRequestException after a successful read.
  - `narrow-shell-playwright-tests.cs` passed both browser tests including every value of FooterIcon at 360px.
- `ganda repo audit --fix` passed 49 checks with zero failures. It reported the live task 707 kitchen and 43 unmatched written paths.

#### Round 1 fixes

- Smoke — Save all six links, open the home page in a fresh signed-out browser at 360×800, tab through the icons, then try saving a bare email address in row 2.
- Expect — The version aligns with Site map above the six icons. The editor identifies Link 2 and the allowed address formats. A failed read keeps the last successful list without an error bar.
- `./bin/dev build` passed with zero warnings and zero errors after correcting enum naming and exhaustiveness diagnostics.
- `./bin/dev test --no-build` ran the three changed project-backed files together. None is a standalone runfile.
  - `footer-links-endpoint-tests.cs` passed all 20 settings endpoint tests, including row-specific validation messages.
  - `assistant-identity-tests.cs` passed all 11 SPA tests, including anonymous fetch, protected cleanup, silent HTTP 500 and reset.
  - `narrow-shell-playwright-tests.cs` passed both tests on the final `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs` run. Earlier runs exposed a mock JSON casing mismatch and a hardcoded viewport inset. The test now serializes the real response and compares the right edges of the rows.
- `DcpPublisher__RandomizePorts=true Postgres__UseDataVolume=false AI__ApiKey='' ./bin/dev run` and Playwright CLI verified the six saved links in a separate signed-out browser, light and dark themes, desktop alignment, mobile wrapping and the row 2 error message.

- `ganda repo audit --fix` passed 50 checks with zero failures and one written-paths warning for 43 unmatched paths.

#### Initial implementation

- Smoke — Sign in as an administrator, open Admin → Footer links, fill in HTTPS and mailto addresses, add a Link entry, move entries both ways and save. Reload, then remove all entries and save again.
- Expect — Only populated entries appear in order immediately and after reload. An empty list removes the whole icon group. Feedback, Site map, render mode and version remain available as before.
- Ran `DcpPublisher__RandomizePorts=true Postgres__UseDataVolume=false AI__ApiKey='' ./bin/dev run` with disposable PostgreSQL and a virtual passkey. Playwright CLI verified the six placeholders, rejection of a missing name, add, reorder, save, reload and remove. An anonymous GET returned only the five published links, then an empty list.
- [Desktop light](evidence/footer-links-page.png) and [desktop dark](evidence/footer-links-page-dark.png) show the editor and footer at 1440×980. [Phone light](evidence/time-warp-page.png) and [phone dark](evidence/time-warp-page-dark.png) show signed-out keyboard focus at 360×800. The [light phone editor](evidence/footer-links-page-phone.png) and [dark phone editor](evidence/footer-links-page-phone-dark.png) show the signed-in layout. See [evidence notes](evidence/readme.md).
- `./bin/dev regenerate-generated` passed and updated the site settings golden.
- `./bin/dev db add-migration FooterLinks` generated the JSON column, default and rollback. Aspire applied the migration.
- `./bin/dev build` passed with zero warnings and errors after splitting the endpoint tests and fixing a variable name.
- `./bin/dev test --no-build` ran the following project-backed files through their class filters. None is a standalone JARIBU_MULTI runfile. The process stopped with exit 143 after the first two suites, so only the three unfinished browser suites were restarted together.
  - `site-settings-endpoint-tests.cs` passed as part of the 20 settings endpoint tests.
  - `footer-links-endpoint-tests.cs` passed in the same suite, including validation, permission denial, stale writes, order, placeholders and the anonymous response.
  - `narrow-shell-render-tests.cs` passed all four tests.
  - `narrow-shell-playwright-tests.cs` passed both tests.
  - `render-mode-footer-playwright-tests.cs` passed both tests.
  - `site-map-playwright-tests.cs` passed its test.
- `./bin/dev check-version` passed.
- `./bin/dev template-smoke` passed the default generated app build, database checks, CLI and Jaribu suites.
- `ganda repo audit --fix` passed 49 checks with zero failures. It reported the live task 711 kitchen and a written-paths warning for 43 unmatched paths.
