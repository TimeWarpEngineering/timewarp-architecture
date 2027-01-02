#region Purpose
// Project-wide using directives so individual files omit repeated imports.
#endregion

global using System.Collections.Concurrent;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Playwright;
global using OneOf;
global using Shouldly;
global using TimeWarp.Architecture.Features.AgentChats;
global using TimeWarp.Architecture.Features.AgentChats.Application;
global using TimeWarp.Architecture.Features.Admin.Roles;
global using TimeWarp.Architecture.Features.Applications;
global using TimeWarp.Architecture.Testing;
global using TimeWarp.DevTools.State;
global using static TimeWarp.Jaribu.TestRunner;
global using WebSpaPlaywright_;
global using DesignSystemCatalogPlaywright_;
global using DesignSystemDrawerPlaywright_;
global using FeedbackAttachmentPlaywright_;
global using Microsoft.AspNetCore.Builder;
global using Microsoft.AspNetCore.Hosting;
global using Microsoft.AspNetCore.Hosting.Server;
global using Microsoft.AspNetCore.Hosting.Server.Features;
global using Microsoft.Extensions.DependencyInjection.Extensions;
global using Microsoft.Extensions.Options;
global using Microsoft.Extensions.Hosting;
global using System.Buffers.Binary;
global using System.IO.Compression;
global using System.Text;
global using System.Reflection;
global using System.Text.Json;
global using System.Text.RegularExpressions;
global using TimeWarp.Architecture;
global using TimeWarp.Architecture.Configuration;
global using TimeWarp.Architecture.Features;
global using TimeWarp.Architecture.Features.AgentLinks;
global using TimeWarp.Architecture.Features.DesignSystem;
global using TimeWarp.Architecture.Features.Identity;
global using TimeWarp.Architecture.Features.Settings;
global using TimeWarp.Architecture.Secrets;
global using TimeWarp.Foundation.Types;
global using TimeWarp.Identity;
#if(postgres)
global using TimeWarp.Architecture.Components;
global using TimeWarp.Architecture.Blobs;
global using TimeWarp.Architecture.Features.Feedback.Application;
global using FeedbackItemId = TimeWarp.Architecture.Features.Feedback.FeedbackItemId;
global using TimeWarp.Architecture.Features.Feedback.Domain;
#endif
