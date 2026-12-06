#region Purpose
// Project-wide using directives so individual files omit repeated imports.
#endregion

#region Design
// Attributes: the global using is the dual-mode MSBuild Using in web-contracts.csproj.
// Package mode keeps the platform namespace. Source mode uses $(RootNamespace).Attributes
// after the sourceName rewrite.
#endregion

global using Ardalis.GuardClauses;
global using FluentValidation;
global using OneOf;
global using OneOf.Types;
global using System.Collections.Generic;
global using System.Collections.Specialized;
global using System.ComponentModel;
global using System.Reflection;
global using TimeWarp.Foundation.Features;
global using TimeWarp.Contracts;
global using TimeWarp.Foundation.Types;
global using TimeWarp.Identity;
global using TimeWarp.Mediator;
global using Microsoft.AspNetCore.Authorization;
global using System.Globalization;
global using TimeWarp.Architecture.Features;
global using TimeWarp.Architecture.Features.Admin.Roles;
#if(postgres)
global using System.Text.Json.Serialization;
#endif
