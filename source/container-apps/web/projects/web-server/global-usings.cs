#region Purpose
// Project-wide using directives so individual files omit repeated imports.
#endregion

#region Design
// The postgres block imports EF, health checks, Aspire connection-string constants, and
// IModule for PostgresDbModule. Other modules import TimeWarp.Modules in the file that uses
// them. Without the postgres flag, template smoke leaves these unused, which is IDE0005.
#endregion

global using TimeWarp.Mediator;
global using FastEndpoints;
global using FluentValidation;
global using Microsoft.AspNetCore.Authentication;
global using Microsoft.AspNetCore.Builder;
global using Microsoft.AspNetCore.Hosting;
global using Microsoft.AspNetCore.ResponseCompression;
global using Microsoft.AspNetCore.SignalR;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.Hosting;
global using Microsoft.Extensions.Options;
global using OneOf;
global using OneOf.Types;
global using System.IO;
global using System.Net.Mime;
global using System.Threading;
global using System.Threading.Tasks;

global using TimeWarp.Architecture.Web.Application;
global using TimeWarp.Architecture.Abstractions;
global using TimeWarp.Architecture.Authorization;
global using TimeWarp.Architecture.Payment;
global using TimeWarp.Architecture.Components;
global using TimeWarp.Architecture.Configuration;
global using TimeWarp.Foundation.Configuration;
global using TimeWarp.Foundation.CorsPolicies;
global using TimeWarp.Architecture.Features.Chat;
global using TimeWarp.Architecture.Features.AgentChats;
global using TimeWarp.Architecture.Features.BrowserLogs.Application;
global using TimeWarp.Architecture.Features.Identity;
global using TimeWarp.Architecture.Features.Identity.Application;
global using TimeWarp.Architecture.Features.Identity.Infrastructure;
global using TimeWarp.Architecture.Features.MeteredCapability.Application;
global using TimeWarp.Architecture.Features.Tip.Application;
global using TimeWarp.X402;
global using TimeWarp.Identity;
global using TimeWarp.Architecture.Services;
global using TimeWarp.Foundation.Types;
global using TimeWarp.Foundation;

#if(postgres)
global using Microsoft.EntityFrameworkCore;
global using Microsoft.Extensions.Diagnostics.HealthChecks;
global using static TimeWarp.Architecture.Aspire.Constants;
global using TimeWarp.Architecture.Persistence;
global using TimeWarp.Modules;
global using TimeWarp.Architecture.Modules;
#endif
