#region Purpose
// Project-wide using directives so individual files omit repeated imports.
#endregion

global using Shouldly;
global using System.Text.Json;
global using static TimeWarp.Jaribu.TestRunner;
global using System.Text.Json.Nodes;
global using TimeWarp.Architecture.Features;
global using TimeWarp.Architecture.Features.Admin.Roles;
global using TimeWarp.Architecture.Features.Analytics;
global using TimeWarp.Architecture.Features.Identity;
global using TimeWarp.Architecture.Web.Contracts.Tests;
global using TimeWarp.Foundation.Types;
global using TimeWarp.Identity;
#if(postgres)
global using TimeWarp.Architecture.Features.Feedback;
#endif
