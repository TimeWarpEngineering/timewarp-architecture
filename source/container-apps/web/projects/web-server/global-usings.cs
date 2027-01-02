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
global using Microsoft.AspNetCore.Authentication.Cookies;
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
global using System.Threading.Channels;
global using System.Threading.Tasks;

global using TimeWarp.Architecture.Web.Application;
global using TimeWarp.Architecture.Abstractions;
global using TimeWarp.Architecture.Authorization;
global using TimeWarp.Architecture.Payment;
global using TimeWarp.Architecture.Components;
global using TimeWarp.Architecture.Configuration;
global using TimeWarp.Architecture.WebBotAuth;
global using TimeWarp.Foundation.Configuration;
global using TimeWarp.Foundation.CorsPolicies;
global using TimeWarp.Architecture.Features.Admin.DirectorySync.Application;
global using TimeWarp.Architecture.Features.Chat;
global using TimeWarp.Architecture.Features.AgentChats;
global using TimeWarp.Architecture.Features.BrowserLogs.Application;
global using TimeWarp.Architecture.Features.Identity;
global using TimeWarp.Architecture.Features.Identity.Application;
global using TimeWarp.Architecture.Features.Identity.Infrastructure;
global using TimeWarp.Architecture.Features.MeteredCapability.Application;
global using TimeWarp.Architecture.Features.Tip.Application;
global using TimeWarp.Architecture.Features.AgenticCheckout;
global using TimeWarp.Architecture.Features.AgenticCheckout.Application;
global using TimeWarp.X402;
global using TimeWarp.Identity;
global using TimeWarp.Architecture.Services;
global using TimeWarp.Foundation.Types;
global using TimeWarp.Foundation;

global using TimeWarp.Architecture.Persistence;
global using TimeWarp.Modules;
#if(postgres)
global using Microsoft.EntityFrameworkCore;
global using Microsoft.Extensions.Diagnostics.HealthChecks;
global using static TimeWarp.Architecture.Aspire.Constants;
global using TimeWarp.Architecture.Modules;
global using Microsoft.AspNetCore.Http.Metadata;
global using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
global using TimeWarp.Architecture.Features.Admin.Principals.Infrastructure;
global using TimeWarp.Architecture.Features.Admin.Roles.Application;
global using TimeWarp.Architecture.Features.AgentLinks.Application;
global using TimeWarp.Architecture.Blobs;
global using TimeWarp.Architecture.Features.Feedback.Application;
global using TimeWarp.Architecture.Features.Feedback.Infrastructure;
global using TimeWarp.Architecture.Features.Settings.Infrastructure;
#endif

global using Microsoft.AspNetCore.Antiforgery;
global using Microsoft.AspNetCore.Authorization;
global using Microsoft.AspNetCore.Components.Authorization;
global using Microsoft.AspNetCore.Components.Server.Circuits;
global using Microsoft.AspNetCore.DataProtection;
global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.HttpOverrides;
global using Microsoft.AspNetCore.OpenApi;
global using Microsoft.AspNetCore.RateLimiting;
global using Microsoft.AspNetCore.Routing;
global using Microsoft.Extensions.AI;
global using Microsoft.Extensions.DependencyInjection.Extensions;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Logging;
global using Microsoft.Extensions.Primitives;
global using Microsoft.IdentityModel.JsonWebTokens;
global using Microsoft.IdentityModel.Protocols.OpenIdConnect;
global using Microsoft.IdentityModel.Tokens;
global using Microsoft.OpenApi;
global using OpenAI;
global using Org.BouncyCastle.Crypto.Parameters;
global using Org.BouncyCastle.Crypto.Signers;
global using Org.BouncyCastle.OpenSsl;
global using System.Buffers;
global using System.Buffers.Text;
global using System.ClientModel;
global using System.Diagnostics.CodeAnalysis;
global using System.Globalization;
global using System.IdentityModel.Tokens.Jwt;
global using System.Net;
global using System.Net.Http.Headers;
global using System.Net.Sockets;
global using System.Reflection;
global using System.Runtime.CompilerServices;
global using System.Security.Claims;
global using System.Security.Cryptography;
global using System.Text.Encodings.Web;
global using System.Text.Json.Nodes;
global using System.Text.Json.Serialization.Metadata;
global using System.Text.Json;
global using System.Text;
global using System.Threading.RateLimiting;
global using TimeWarp.Architecture.Abuse;
global using TimeWarp.Architecture.AgentDiscovery;
global using TimeWarp.Architecture.Features.Admin.Principals;
global using TimeWarp.Architecture.Features.Admin.Roles.Infrastructure;
global using TimeWarp.Architecture.Features.AgentChats.Application;
global using TimeWarp.Architecture.Features.AgentLinks.Infrastructure;
global using TimeWarp.Architecture.Features.Applications;
global using TimeWarp.Architecture.Features.Profiles.Application;
global using TimeWarp.Architecture.Features.Profiles.Infrastructure;
global using TimeWarp.Architecture.Features.Settings;
global using TimeWarp.Architecture.Features;
global using TimeWarp.Architecture.Features.Admin.Roles;
global using TimeWarp.Architecture.Mail;
global using TimeWarp.Mail;
global using TimeWarp.Mail.Inbound;
global using TimeWarp.Architecture.Secrets;
global using TimeWarp.Architecture.Versioning;
global using TimeWarp.Architecture.Web.Spa;
global using TimeWarp.Foundation.Features;
global using TimeWarp.State.DevTools.Export;
global using TimeWarp.State.Telemetry;
global using TimeWarp.State;
global using Microsoft.Extensions.Caching.Memory;
global using TimeWarp.Architecture.Features.Profiles.Domain;
