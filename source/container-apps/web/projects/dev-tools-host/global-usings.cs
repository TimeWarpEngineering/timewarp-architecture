#region Purpose
// Project-wide using directives for the DevTools host.
#endregion

#region Design
// One list so individual files need no using directives. TimeWarp.State brings ClientPipeline, the
// pipeline marker AddGeneratedMediator takes; TimeWarp.Mediator.Generated is the generator's output.
#endregion

global using Microsoft.AspNetCore.Builder;
global using TimeWarp.DevTools.Shell;
global using TimeWarp.Mediator.Generated;
global using TimeWarp.State;
