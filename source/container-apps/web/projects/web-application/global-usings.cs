#region Purpose
// Project-wide using directives so individual files omit repeated imports.
#endregion

global using FluentValidation;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Options;
global using OneOf;
global using OneOf.Types;
global using TimeWarp.Architecture.Abstractions;
global using TimeWarp.Architecture.Authorization;
global using TimeWarp.Architecture.Payment;
global using TimeWarp.Foundation.Behaviors;
global using TimeWarp.Foundation.Types;
global using TimeWarp.Identity;
global using TimeWarp.Architecture.Features.Identity.Application;
global using TimeWarp.Mediator;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.Hosting;
global using Microsoft.Extensions.Logging;
global using System.Buffers;
global using System.Buffers.Text;
global using System.Collections.Concurrent;
global using System.Diagnostics;
global using System.Diagnostics.CodeAnalysis;
global using System.Diagnostics.Metrics;
global using System.IO;
global using System.Net;
global using System.Net.Sockets;
global using System.Net.WebSockets;
global using System.Security.Claims;
global using System.Security.Cryptography;
global using System.Globalization;
global using System.Text;
global using System.Text.Json;
global using System.Text.Json.Nodes;
global using System.Text.RegularExpressions;
global using System.Threading.RateLimiting;
global using TimeWarp.Architecture.Features;
global using TimeWarp.Architecture.Features.Admin.Roles;
global using TimeWarp.Architecture.Features.Admin.Roles.Domain;
global using TimeWarp.Architecture.Features.AgentLinks.Domain;
global using TimeWarp.Architecture.Features.Profiles.Domain;
global using TimeWarp.Architecture.Secrets;
global using TimeWarp.Foundation.Configuration;
global using TimeWarp.Foundation.Features;
global using TimeWarp.Mediator.Generated;
global using TimeWarp.Multiavatar;
global using TimeWarp.X402;
#if(postgres)
global using System.Net.Mime;
global using TimeWarp.Architecture.Features.Feedback.Domain;
global using TimeWarp.Architecture.Mail;
global using TimeWarp.Architecture.Versioning;
#endif
