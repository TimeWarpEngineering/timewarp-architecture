#region Purpose
// Evaluation mode for IEntraSignInPolicy — challenge vs sync-hit vs bootstrap-create vs link.
#endregion

#region Design
// Disabling Microsoft 365 blocks every mode, including tickets in progress and pending merge
// confirmations. Existing sessions and credentials stay. Link refusals return to Settings.
// SyncHit, BootstrapCreate, and Link call IEntraSignInPolicy with the token tid. Restricted mode
// requires that tid to be the home tenant (EntraAuthenticationOptions.HomeTenantId) or in the
// site-settings accepted list; Any accepts any non-empty tid. EntraAllowBootstrap gates Create
// only — sync-hit of an active EntraAccount still issues a session. Link uses the same tenant
// acceptance without EntraAllowBootstrap.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public enum EntraSignInMode
{
  Challenge = 0,
  SyncHit = 1,
  BootstrapCreate = 2,
  Link = 3
}
