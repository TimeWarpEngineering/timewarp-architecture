#region Purpose
// Registers the Counter route and authorize policy; markup and behavior live in CounterPage.razor.
#endregion

namespace TimeWarp.Architecture.Features.Counters;

[Page("/Counter", Policy = PermissionIds.DeveloperAccess, Navigable = true, Description = "Demo counter the agent can increment.", AgentActions = [typeof(CounterState.IncrementCounterActionSet.Action)])]
[Nav(NavGroup.Demos, Order = 1)]
[Authorize(Policy = PermissionIds.DeveloperAccess)]
partial class CounterPage;
