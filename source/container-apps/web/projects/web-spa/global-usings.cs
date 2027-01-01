#region Purpose
// Project-wide using directives so individual files omit repeated imports.
#endregion

#region Design
// ParentComponent and IAttributeComponent are aliased from TimeWarp.Components so they do not
// clash with FluentUI's CssBuilder.
// System.Net: imported only with the api flag. Without that flag the mock API service is
// excluded, and the using would be IDE0005.
#endregion

#region Open Questions
// Q1 (2026-12-04, review): Moving CssBuilder call sites from FluentUI to TimeWarp.Components
// waits on API parity.
#endregion

#pragma warning disable IDE0005 // Global usings are consumed across .cs and .razor; per-line unused is a false positive after razor/@code splits.

global using Ardalis.GuardClauses;
global using Icons = Microsoft.FluentUI.AspNetCore.Components.Icons;
global using TimeWarp.State;
global using Blazored.LocalStorage;
global using Blazored.SessionStorage;
global using FluentValidation;
global using FluentValidation.Results;
global using Grpc.Net.Client.Web;
global using Grpc.Net.Client;
global using TimeWarp.Mediator;

global using Microsoft.AspNetCore.Authorization;
global using Microsoft.AspNetCore.Components.Forms;
global using Microsoft.AspNetCore.Components.Web;
global using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
global using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
global using Microsoft.AspNetCore.Components;
global using Microsoft.AspNetCore.Components.Authorization;
global using Microsoft.AspNetCore.Components.WebAssembly.Authentication.Internal;
global using Microsoft.AspNetCore.SignalR.Client;
global using Microsoft.Extensions.AI;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Logging;
global using Microsoft.Extensions.Options;
global using Microsoft.FluentUI.AspNetCore.Components;
global using Microsoft.FluentUI.AspNetCore.Components.Utilities;
global using Microsoft.JSInterop;
global using OneOf;
global using TimeWarp.Architecture.Common.Interfaces;
global using TimeWarp.Features.Routing;
#if(grpc)
global using ProtoBuf.Grpc.Client;
#endif

global using System;
global using System.Collections.Concurrent;
global using System.Runtime.CompilerServices;
global using System.Diagnostics.CodeAnalysis;
global using System.Globalization;
#if(api)
global using System.Net;
#endif
global using System.Net.Http;
global using System.Net.Http.Json;
global using System.Reflection;
global using System.Security.Claims;
global using System.Text.Json;
global using System.Text.RegularExpressions;
global using System.Threading;
global using System.Threading.Tasks;

global using TimeWarp.Architecture.Components;

global using ParentComponent = TimeWarp.Components.ParentComponent;
global using IAttributeComponent = TimeWarp.Components.IAttributeComponent;
global using TimeWarp.Architecture.Configuration;
global using TimeWarp.Architecture.Authorization;
global using TimeWarp.Architecture.Features;
global using TimeWarp.Architecture.Features.Applications;
global using TimeWarp.Architecture.Features.AgentChats;
global using TimeWarp.Architecture.Features.Authorization;
global using TimeWarp.Architecture.Features.Identity;
global using TimeWarp.Architecture.Features.Settings;
global using TimeWarp.Architecture.Features.Admin.SiteSettings;
global using TimeWarp.Architecture.Features.Chat;
global using TimeWarp.Architecture.Features.Analytics;
global using TimeWarp.Architecture.Features.Profiles;
global using TimeWarp.Architecture.Features.AgentLinks;
#if(postgres)
global using TimeWarp.Architecture.Features.Feedback;
#endif
global using TimeWarp.Architecture.Hubs;
global using TimeWarp.Architecture.Pipeline.NotificationPostProcessor;
global using TimeWarp.Architecture.Pipeline.NotificationPreProcessor;
global using TimeWarp.Architecture.Services;
global using TimeWarp.Features.ActionTracking;
global using TimeWarp.Features.StateTransactions;
global using TimeWarp.State.Extensions;
global using TimeWarp.State.Plus.Extensions;
global using TimeWarp.State.Plus.State;
global using static TimeWarp.Architecture.AuthorizationConstants;
global using TimeWarp.Architecture.Features.Counters;
#if(grpc)
global using TimeWarp.Architecture.Features.Superheros;
#endif
#if(api)
global using TimeWarp.Architecture.Features.WeatherForecasts;
#endif

global using TimeWarp.Foundation;
global using TimeWarp.Foundation.Features;
global using TimeWarp.Foundation.Types;
global using IBaseRequest = TimeWarp.Foundation.Features.IBaseRequest;
global using TimeWarp.Foundation.Configuration;
global using Markdig;
global using Markdig.Syntax;
global using Markdig.Syntax.Inlines;
global using Microsoft.AspNetCore.Components.AI;
global using Microsoft.AspNetCore.Components.Rendering;
global using Microsoft.AspNetCore.Components.Routing;
global using Microsoft.AspNetCore.Components.WebAssembly.Http;
global using System.Diagnostics;
global using System.Linq.Expressions;
global using System.Net.Http.Headers;
global using System.Text;
global using System.Text.Json.Nodes;
global using System.Text.Json.Serialization;
global using System.Text.Json.Serialization.Metadata;
global using TimeWarp.Architecture.Features.Admin.Ai;
global using TimeWarp.Architecture.Features.Admin.Principals;
global using TimeWarp.Architecture.Features.Admin.Roles;
global using TimeWarp.Architecture.Features.DesignSystem;
global using TimeWarp.Features.JavaScriptInterop;
global using TimeWarp.Identity;
global using TimeWarp.Mediator.Generated;

//-:cnd:noEmit
#if DEBUG
global using TimeWarp.State.DevTools.Wasm;
global using TimeWarp.State.Telemetry;
#endif
//+:cnd:noEmit
#if(postgres)
global using TimeWarp.Architecture.Features.Admin.Feedback;
global using TimeWarp.Architecture.Features.Admin.Jobs;
#endif
