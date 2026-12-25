# Show the surviving account where admin pages name a merged one

## Description

After two accounts merge, old records keep naming the retired account. An administrator who reads such a record sees an id that nobody uses any more, and nothing says who it is now. The admin pages should show the surviving account next to the recorded one. The records themselves do not change.

Approved by Steven on 2026-12-25 as the second part of task 678.

## Propagation

likely

## Depends on

- 678

## Evidence

The cited code was read on master at `2a13ab724` (2026-12-25). All paths are under `source/container-apps/web/`.

- `projects/web-spa/features/admin/ai/pages/AiPage.razor:137` shows who set the site's chat key as a bare id.
- `projects/web-spa/features/admin/feedback/pages/FeedbackAdminItemPage.razor` lists the activity on an item but does not show who wrote an entry. The response already contains `AuthorPrincipalId`. After a merge the item names the surviving account as owner, and nothing shows that an older reply was written as the retired one.
- `features/admin/principals/list-principals/` and `get-principal/` return `IsActive` and `IsQuarantined` but not `MergedIntoPrincipalId`. A merged account looks the same as any other inactive one.

## Requirements

- Use the lookup from task 678 that follows a merged account to the surviving one, also through several merges. Do not write a second one. Ask once per page, not once per row.
- **Admin, AI:** when the account that set the key was merged, show the surviving account and keep the recorded id visible.
- **Admin, Feedback:** when the author of an entry was merged, say so on that entry, with the surviving account and the recorded id. Other entries look as they do today.
- **Admin, Principals:** the list and the detail page show that an account was merged, and link to the surviving account.
- Show a name only to a caller with `admin.profiles.read`, as `FeedbackOwnerNames` does. Others see ids. The person who filed the feedback still gets no author ids.
- Resolve on the server. The browser does not follow the chain.
- An account that was not merged causes no change on any page.

## Checklist

- [ ] Add the resolved account to the three responses, and show it on the pages.
- [ ] Test each response with an account that was merged twice, and with one that was not merged.
- [ ] Test that a caller without `admin.profiles.read` gets ids and no names.
- [ ] Test that the filer's own view of the feedback is unchanged.
- [ ] Check the pages in the running app, in light and dark, at a narrow width.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, `dev template-smoke` passes, and `ganda repo audit` passes.

## Notes

Slices may not reference each other (TWA0009), so the lookup is reached through platform code.

## Session

- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)
