#region Purpose
// Registers the Admin/Principals/{id} route and authorize policy; markup and behavior live in PrincipalDetailPage.razor.
#endregion

#region Design
// Task 328. Not navigable: the Principals list is the entry. admin.principals.read opens the
// page; the profile card sits inside an AuthorizeView on admin.profiles.read (the server also
// returns a null profile without it), and the role editor inside one on admin.principals.manage
// (SetPrincipalRoles enforces the same policy). This page is the single role-editing surface.
// Role and agent-scope checkbox sets live on the page. Save sends the commands built from them.
// Status and profile facts are a DefinitionList. The value can be text or a code element.
// Display name and email hooks sit on a span inside the value, so the hook text is the value.
// A blank term would be omitted; these terms are fixed words.
// Task 543: the role set and the agent-scope set each report a dirty bit against the set
// copied on open and after that set's successful save. DisposeAsync clears both keys and
// then releases the store subscription.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Principals;

[Page("/Admin/Principals/{PrincipalId:Guid}", Policy = PermissionIds.AdminPrincipalsRead)]
[Authorize(Policy = PermissionIds.AdminPrincipalsRead)]
partial class PrincipalDetailPage;
