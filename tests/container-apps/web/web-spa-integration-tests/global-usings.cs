#region Purpose
// Project-wide using directives so individual files omit repeated imports.
#endregion

global using TimeWarp.Features.Cloning;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.Options;
#if(api)
global using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
#endif
global using Microsoft.FluentUI.AspNetCore.Components;
global using Shouldly;
global using System.Text.Json;
global using TimeWarp.Architecture.Features.Applications;
global using TimeWarp.Architecture.Features.Counters;
#if(api)
global using TimeWarp.Architecture.Features.WeatherForecasts;
#endif
global using TimeWarp.Architecture.JsonSerializer.Tests;
global using TimeWarp.Architecture.Services;
global using TimeWarp.Architecture.Testing;
global using TimeWarp.Architecture.Web.Spa.Integration.Tests.Infrastructure;
global using OneOf;
global using TimeWarp.Mediator;
global using TimeWarp.State;
global using TimeWarp.State.Plus.Extensions;
global using TimeWarp.Jaribu;
global using TimeWarp.Foundation.Types;
global using static TimeWarp.Jaribu.TestRunner;
global using Blazored.LocalStorage;
global using Blazored.SessionStorage;
global using CatalogAgent_;
global using FakeItEasy;
global using FakeItEasy.Core;
global using FluentValidation.Results;
global using Microsoft.AspNetCore.Authorization;
global using Microsoft.AspNetCore.Components;
global using Microsoft.AspNetCore.Components.AI;
global using Microsoft.AspNetCore.Components.Authorization;
global using Microsoft.AspNetCore.Components.HtmlRendering.Infrastructure;
global using Microsoft.AspNetCore.Components.RenderTree;
global using Microsoft.AspNetCore.Components.Rendering;
global using Microsoft.AspNetCore.Components.Routing;
global using Microsoft.AspNetCore.Components.Web;
global using Microsoft.AspNetCore.Components.Web.HtmlRendering;
global using Microsoft.Extensions.AI;
global using Microsoft.Extensions.FileProviders;
global using Microsoft.Extensions.Hosting;
global using Microsoft.Extensions.Logging;
global using Microsoft.Extensions.Logging.Abstractions;
global using Microsoft.JSInterop;
global using NotificationCopy_;
global using System.Collections.Concurrent;
global using System.Diagnostics;
global using System.Globalization;
global using System.Net;
global using System.Reflection;
global using System.Reflection.Emit;
global using System.Runtime.CompilerServices;
global using System.Runtime.ExceptionServices;
global using System.Security.Claims;
global using System.Text.Json.Nodes;
global using System.Text.Json.Serialization;
global using System.Text.Json.Serialization.Metadata;
global using System.Text.RegularExpressions;
global using TimeWarp.Amuru;
global using TimeWarp.Architecture;
global using TimeWarp.Architecture.Abstractions;
global using TimeWarp.Architecture.Common.Interfaces;
global using TimeWarp.Architecture.Components;
global using TimeWarp.Architecture.Configuration;
global using TimeWarp.Architecture.Features;
global using TimeWarp.Architecture.Features.Admin.Ai;
global using TimeWarp.Architecture.Features.Admin.Principals;
global using TimeWarp.Architecture.Features.Admin.Roles;
global using TimeWarp.Architecture.Features.Admin.DirectorySync;
global using TimeWarp.Architecture.Features.Admin.SiteSettings;
global using TimeWarp.Architecture.Features.AgentChats;
global using TimeWarp.Architecture.Features.AgentLinks;
global using TimeWarp.Architecture.Features.Analytics;
global using TimeWarp.Architecture.Features.Authorization;
global using TimeWarp.Architecture.Features.DesignSystem;
global using TimeWarp.Architecture.Features.Identity;
global using TimeWarp.Architecture.Features.Profiles;
global using TimeWarp.Architecture.Features.Settings;
global using TimeWarp.Architecture.Web.Spa;
global using TimeWarp.Architecture.Web.Spa.Integration.Tests.Components;
global using TimeWarp.Architecture.Web.Spa.Integration.Tests.Features.Analytics;
global using TimeWarp.Architecture.Web.Spa.Integration.Tests.Features.Identity;
global using TimeWarp.Features.JavaScriptInterop;
global using TimeWarp.Features.Routing;
global using TimeWarp.Foundation;
global using TimeWarp.Foundation.Features;
global using TimeWarp.Identity;
global using TimeWarp.State.Telemetry;
global using global::Aspire.Hosting;
global using global::Aspire.Hosting.Testing;
#if(api)
global using System.Net.Http;
global using System.Text;
global using TimeWarp.Architecture.Features.TodoItems;
#endif
#if(grpc)
global using Grpc.Core;
global using TimeWarp.Architecture.Features.Superheros;
global using TimeWarp.Foundation.Configuration;
#endif
#if(postgres)
global using TimeWarp.Architecture.Features.Admin.Feedback;
global using TimeWarp.Architecture.Features.Feedback;
#endif
