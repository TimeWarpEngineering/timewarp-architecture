# Put the TimeWarp social links in the footer

## Description

The footer shows the render mode, page links such as Feedback and Site map, and the version. It has no link to where people can find TimeWarp. Add a small row of social icons to the footer, each one opening the matching profile.

Apps made from this template are not TimeWarp. The links must be settings, so that each app shows its own accounts, or none.

## Evidence

Read on 2026-12-26:

- The footer is in `source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor` (`<footer class="twe-footer">`, line 515). The page links are in `<nav class="twe-footer__nav">`, line 546, and come from the page registry, which holds only pages of the app.
- The names, logos and colors that differ per app are in `BrandOptions` (`web-server/appsettings.json:38`), checked at startup by `BrandOptionsValidator`. There is no setting for social links.
- `timewarp-simple-icons` is already referenced (`Directory.Packages.props:282`, `web-spa.csproj:94`) and not used yet.
- The package has icons named `GithubIcon`, `XIcon`, `DiscordIcon`, `LinkedinIcon` and `YoutubeIcon`. It has none for email, so use the Fluent mail icon there.

## The links

Six, in this order:

| Name | Address |
| --- | --- |
| GitHub | `https://github.com/TimeWarpEngineering` |
| X | `https://x.com/StevenTCramer` |
| Discord | one of the two invites below |
| LinkedIn | placeholder, no address known yet |
| YouTube | placeholder, no address known yet |
| Email | placeholder, no public contact address known yet |

- A placeholder is an entry in the settings with an empty address. It is not shown in the footer. Filling in the address makes the icon appear, with no code change.
- TimeWarp's website uses two different Discord invites: `https://discord.gg/7F4bS2T` and `https://discord.gg/A55JARGKKP`.

## Checklist

- [ ] Add an ordered list of social links to the settings, each with a name, an address and an icon. `BrandOptions` is the likely place.
- [ ] Check the list at startup: a name is required, the address is empty, an absolute `https` address or a `mailto:` address, and an unknown icon is refused.
- [ ] Show the links that have an address in the footer as icons. When there are none, show nothing, not an empty group.
- [ ] Choose the icon source. `timewarp-simple-icons` has the five brand icons and is already installed, so try it first.
- [ ] Give each link an accessible name and a tooltip, a visible focus ring, and enough contrast in the light and the dark theme.
- [ ] Set TimeWarp's own links for this site. A new app from the template starts with the same six entries, all with empty addresses.
- [ ] Before adding Discord, open both invites and use one that is still valid and does not expire. If neither qualifies, leave its address empty and say so in `work.md`.
- [ ] Add tests: links shown in order, a placeholder not shown, no links at all, and bad settings refused at startup.
- [ ] Look at the footer on a phone width and on a desktop, in both themes. The existing tests for the narrow layout, the render mode and the site map must still pass.

## Constraints

- Keep Feedback, Site map, the render mode icon and the version as they are.
- The links are plain links to other sites. Load no script, picture or font from a social network.
- Task 707 removes `timewarp-heroicons`. It does not touch `timewarp-simple-icons`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked for this task on 2026-12-26: the footer has feedback and the site map, and the socials belong there too. He named GitHub, X, Discord and probably email, said placeholders are fine, and left the rest of the set to the agent. LinkedIn and YouTube were added as the usual ones for a software company.
