# Footer links that an administrator manages, starting with the socials

## Description

The footer shows the render mode, page links such as Feedback and Site map, and the version. It has no link to where people can find the company. Add a row of icon links to the footer, and an admin page where an administrator adds, changes, orders and removes them.

Apps made from this template are not TimeWarp. The links are stored with the site settings, so each app has its own, and nobody edits code or configuration to change them.

## The links a new app starts with

Six entries in this order, all with an empty address: GitHub, X, Discord, LinkedIn, YouTube, Email.

An entry with an empty address is a placeholder. The admin page shows it, the footer does not. Filling in the address makes the icon appear.

## Evidence

Read on 2026-12-26:

- The footer is in `source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor` (`<footer class="twe-footer">`, line 515). The page links in `<nav class="twe-footer__nav">`, line 546, come from the page registry, which holds only pages of the app.
- Site settings are one stored row: `source/libraries/timewarp-identity/settings/site-settings.cs`. A new row is made from the defaults in code, never from configuration.
- The features for them are in `source/container-apps/web/features/settings/`. Settings that are saved apart have a command of their own, such as `update-assistant-name`, so that one page cannot overwrite the values of another.
- Admin pages for site settings are in `source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/`.
- Reading all site settings needs a permission. The assistant's name is shown to everybody, so it has a small public read of its own: `get-assistant-identity`. The footer needs the same.
- `timewarp-simple-icons` is already referenced (`Directory.Packages.props:282`, `web-spa.csproj:94`) and not used yet. It has `GithubIcon`, `XIcon`, `DiscordIcon`, `LinkedinIcon` and `YoutubeIcon`. It has none for email, so use the Fluent mail icon there.

## Checklist

- [ ] Store an ordered list of footer links with the site settings. Each has a name, an address and an icon. Add the migration, and give an existing database the six placeholders too.
- [ ] Add a command that saves the list, with the same write permission and the same version check as the other site settings.
- [ ] Refuse bad input on the server: a missing name, an address that is not empty, `https` or `mailto:`, an unknown icon, and a list or a text that is too long.
- [ ] Add a public read that returns only the links with an address, in order.
- [ ] Add the admin page: add, change, move up and down, and remove a link. Choose the icon from a short fixed list, with a plain link icon for anything else. Show which entries are placeholders.
- [ ] Show the links as icons in the footer. When there are none, show nothing, not an empty group. A saved change shows without a new deployment.
- [ ] Give each link an accessible name and a tooltip, a visible focus ring, and enough contrast in the light and the dark theme.
- [ ] Add tests: order, placeholders, no links, refused input, a caller without the permission, and the public read showing nothing but the shown links.
- [ ] Look at the footer and the admin page on a phone width and on a desktop, in both themes. The existing tests for the narrow layout, the render mode and the site map must still pass.
- [ ] Write in the results that TimeWarp's own addresses still have to be entered on the admin page of arch.timewarp.work after the deployment.

## TimeWarp's own addresses

For the administrator to enter. Do not put them in the template's code.

- GitHub: `https://github.com/TimeWarpEngineering`
- X: `https://x.com/StevenTCramer`
- Discord: the website uses two different invites, `https://discord.gg/7F4bS2T` and `https://discord.gg/A55JARGKKP`. Use one that still works and does not expire.
- LinkedIn, YouTube and email: not known yet, so they stay placeholders.

## Constraints

- Keep Feedback, Site map, the render mode icon and the version as they are.
- The links are plain links. Load no script, picture or font from a social network.
- Task 707 removes `timewarp-heroicons`. It does not touch `timewarp-simple-icons`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked for this task on 2026-12-26. He named GitHub, X, Discord and probably email, said placeholders are fine, and left the rest of the set to the agent. LinkedIn and YouTube were added as the usual ones for a software company. He then asked for the links to be managed on the admin page.
