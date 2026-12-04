#region Purpose
// Project-wide using directives so individual files omit repeated imports.
#endregion
#region Design
// Attributes come from a dual-mode MSBuild <Using> in api-contracts.csproj: package mode keeps the
// platform namespace; source mode uses $(RootNamespace).Attributes after the sourceName rewrite.
#endregion

global using Ardalis.GuardClauses;
global using FluentValidation;
global using OneOf;
global using System.Collections.Specialized;
global using TimeWarp.Foundation.Features;
global using TimeWarp.Contracts;
global using TimeWarp.Foundation.Types;
global using TimeWarp.Mediator;
global using TimeWarp.Identity;
