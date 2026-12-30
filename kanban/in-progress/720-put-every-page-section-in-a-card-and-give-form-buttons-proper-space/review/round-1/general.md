# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d9984ef4728a62536c4a4fbb43aaf27696441a99..0a0e658162e75788313bd383a7870780ddd547a8
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/source/features/ask-tag.ts:344

Violation. The new cards let Ask's Tag send text that the page marks as secret. Trigger (produced): a chat target is stored, and the person uses Tag in Ask to pick the Chat target card on /Admin/AI or /Profile. Card puts data-ask-tag on its root. Before this change neither Chat target section was inside a Card or Section, so the section text could not be picked; only its fields could. visibleText() skips data-ask-tag-private and hidden nodes but ignores data-agent-secret, and it returns up to 300 characters. On /Admin/AI, title, description and 'Configured, <model> at <endpoint>, ends in …<suffix>' fit within that limit, usually with part or all of the setter id. On /Profile the suffix is in <span data-agent-secret>. AskTagPayload sends the text to the model and page_context.tags repeats it. Impact: the AiPage and ProfilePage Design regions say page_context reads these values as [redacted], and that no longer holds for tagged cards. Pages that already had secrets inside cards, such as the credential lists, have the same gap. Fix: in ask-tag.ts, make visibleText (and the heading path in labelOf) emit [redacted] for text under data-agent-secret, reusing secretAttribute and redactedText from page-surface.ts. Do not mark each page by hand. Recurrence: add a Tag case to the page-context redaction Playwright test that picks the Chat target card and checks the suffix is absent. Found by reading the code; no command was run in a browser.

### M2 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:346

Violation. Role detail, a page the task names for the button check, still breaks rules 1, 3 and 4. Trigger (produced): open an editable role, see evidence/admin-roles-834b9073-d5ff-40b3-938a-968c23fa76cc.png. The permission tree starts 16px under the role form's Cancel/Save row, in the same card and with no heading. It has its own Save, a bare FluentButton outside FormActions, left-aligned and touching the last checkbox. The card therefore has two buttons both named Save for different data. In the Agent scopes card, 'Save agent scopes' is a full-width button outside FormActions. The resume note settled this case for Profile: a part with its own buttons that the form's Save does not save is a section of its own. work.md says only that the role forms are fine and does not list this. Fix: give permissions their own Section titled 'Permissions' with the same LoadingActionType, wrap each tree in a FormSection followed by FormActions, and keep the data-qa values (RolePermissionEditor, SaveRolePermissions, RoleAgentScopeEditor, SaveRoleAgentScopes). Retake the Role detail screenshot and run the role page tests. Recurrence: the later build check noted in work.md should flag a submit or save button outside FormActions.

### M3 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:231

Opportunity. On /Profile the description of the new Profile picture card sits lower under its title than in the two cards below it. Trigger (produced): evidence/profile.png and profile-dark-390.png show about 46px from title to description in Profile picture and 38px in Profile and Chat target. The gap from the description to the content is also smaller, 12px against 24px. Cause: this card uses Section Title and Description (Card title margin 16px, description margin 12px), while the others use FormSection (8px and 24px). Impact: this is the same fault resume item 2 asked to fix for Answer scope on /Admin/AI, now introduced on Profile by the item 3 change. Fix: make the title-to-description and description-to-content spacing of Section match FormSection in the shared component, so no page has to choose. If that reaches too far, render this heading through the same component as its neighbours. Retake the Profile screenshots.

### M4 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:281

Violation. The Profile form card loses its title while it loads. Trigger (produced): open /Profile while FetchProfileData is running. The page passes an empty <HeaderContent /> to hide Section's title. Section then sets CardTitle to null and renders only the spinner, so the second card is a spinner with no heading. Before this change the card showed 'Profile' above the spinner. Impact: the task says loading states must not change, and the resume note says to keep the loading state. The empty fragment also works around a required Title parameter. Fix: remove <HeaderContent /> and the <ChildContent> wrapper, give the Section Title="Profile" and Description="How you appear on this account.", and leave the first FormSection without a title or description. One heading then shows in both states. Do it together with M3 so the spacing matches. Recurrence: a render test that checks the Profile card heading is present while the fetch is active.

### M5 — Severity: nit — Status: open

- Location: source/container-apps/web/projects/web-spa/wwwroot/css/tokens.css:122

Opportunity, documentation drift. The comment on the form spacing tokens still says 'pb-12 / space-y-12 (48px) → --twe-space-12' as the FormSection rhythm. Trigger (produced): FormSection.razor.css now uses --twe-space-6 on each side of the divider, and no form component uses --twe-space-12. Impact: the token file, which ships to generated apps, contradicts the component, the tw-blazor skill and the Forms sample. Fix: say that the section gap is --twe-space-6 on each side of the divider, and that --twe-space-12 is for larger blocks such as EmptyState.

### M6 — Severity: suggestion — Status: open

- Location: kanban/in-progress/720-put-every-page-section-in-a-card-and-give-form-buttons-proper-space/work.md:128

Opportunity. The record of the remaining-pages check is incomplete. The task says to fix a small break and list anything larger in work.md. The inventory says only that 'The other pages already use cards for their content sections', which covers rule 1 and not rules 3 and 4. Trigger (produced): these pages save fields with a bare FluentButton outside FormActions: PrincipalDetailPage.razor:437 (Roles) and :480 (Principal agent scopes), FeedbackAdminItemPage.razor:241 (Reply to filer) and :252 (Internal note), and FeedbackItemPage.razor:102 (Reply). Impact: Steven will decide on a build check from this list, and it hides pages that would fail or need an exception. Fix: move those buttons into FormSection plus FormActions where that is a small change, or list each page in work.md with the reason it was left. Include them in the notes on the later build check.

## Reviewer notes

I reviewed the whole diff against the task, the resume note, the goal restatement and the recorded gates, and read the code it reaches: Section, Card, the form components, IntegrationCard, Ask Tag, page-surface, the role forms and every page that uses TimeWarpPage.

Shared components: the new FormSection selector draws the divider only before an adjacent FormSection or FormActions. All callers place them as direct siblings, so the rule applies on AI, Authentication, Footer links, Profile, New role, Role detail, Feedback and the Forms sample. FormContainer gets no second gap because its content wrapper comes before the buttons. The Purpose and Design regions and the tw-blazor skill agree with the rule, except the stale token comment (M5).

Pages, from the screenshots: AI has five clear cards with even title spacing, and the Chat API row reads as a row and not a second card. Authentication reads as one form with two parts. Footer links reads well at desktop width; at 390px the links are separated by space only, which is acceptable. Setup uses the shared Card for both blocks. The Forms sample shows two parts, a divider and the buttons, with correct text. Todo Item has one card. Titles match the content on all seven required pages. Profile has a spacing mismatch between its cards (M3) and loses a title while loading (M4). Role detail still mixes two separately saved parts in one card (M2).

Behaviour: fields, validation, dispatches and data-qa attributes are unchanged in the diff. The side effect of adding Card is that Ask Tag can now pick the Chat target sections and read text marked data-agent-secret (M1).

Record: the build, targeted tests, skill lint, version check, template smoke and audit are recorded and cover the change. The inventory of remaining pages is incomplete (M6). Conclusion: the core fix is sound, and a fix pass is needed for the six open findings.
