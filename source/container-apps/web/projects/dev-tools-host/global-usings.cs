#region Purpose
// Project-wide using directives for the DevTools host.
#endregion

#region Design
// One list so individual files need no using directives. TimeWarp.State brings ClientPipeline, the
// pipeline marker AddGeneratedMediator takes; TimeWarp.Mediator.Generated is the generator's output.
// TimeWarp.DevTools.State brings AddState, the State inspector plugin's registration.
#endregion

global using Microsoft.AspNetCore.Builder;
global using Microsoft.CodeAnalysis.CSharp;
global using Microsoft.CodeAnalysis.CSharp.Syntax;
global using TimeWarp.DevTools.Diagrams.Catalog;
global using TimeWarp.DevTools.Diagrams.Reading;
global using TimeWarp.Ramani.DevTools;
global using TimeWarp.DevTools.Diagrams;
global using TimeWarp.DevTools.RepoExplorer;
global using TimeWarp.DevTools.Shell;
global using TimeWarp.DevTools.State;
global using TimeWarp.Mediator.Generated;
global using TimeWarp.Muundo.DevTools;
global using TimeWarp.State;
