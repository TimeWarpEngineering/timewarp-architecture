#region Purpose
// Project-wide using directives so individual files omit repeated imports.
#endregion

global using Microsoft.EntityFrameworkCore;
global using Shouldly;
global using TimeWarp.Architecture.Features.Identity.Infrastructure;
global using TimeWarp.Architecture.Features.Profiles.Application;
global using TimeWarp.Architecture.Features.Profiles.Domain;
global using TimeWarp.Architecture.Features.Profiles.Infrastructure;
global using TimeWarp.Architecture.Persistence;
global using static TimeWarp.Jaribu.TestRunner;
global using Microsoft.EntityFrameworkCore.Diagnostics;
global using Microsoft.EntityFrameworkCore.Infrastructure;
global using Microsoft.EntityFrameworkCore.Metadata;
global using Microsoft.EntityFrameworkCore.Migrations;
global using Microsoft.EntityFrameworkCore.Migrations.Operations;
global using Microsoft.Extensions.Logging;
global using Microsoft.Extensions.Logging.Abstractions;
global using Npgsql;
global using System.Collections.Concurrent;
global using System.Data.Common;
global using System.Reflection;
global using TimeWarp.Architecture.Abstractions;
global using TimeWarp.Architecture.Authorization;
global using TimeWarp.Architecture.Features;
global using TimeWarp.Architecture.Features.Admin.Principals.Infrastructure;
global using TimeWarp.Architecture.Features.Admin.Roles.Application;
global using TimeWarp.Architecture.Features.Admin.Roles;
global using TimeWarp.Architecture.Features.Admin.Roles.Domain;
global using TimeWarp.Architecture.Features.Admin.Roles.Infrastructure;
global using TimeWarp.Architecture.Features.AgentLinks;
global using TimeWarp.Architecture.Features.AgentLinks.Domain;
global using TimeWarp.Architecture.Features.AgentLinks.Infrastructure;
global using TimeWarp.Architecture.Features.Feedback.Application;
global using FeedbackItemId = TimeWarp.Architecture.Features.Feedback.FeedbackItemId;
global using FeedbackAttachmentId = TimeWarp.Architecture.Features.Feedback.FeedbackAttachmentId;
global using TimeWarp.Architecture.Features.Feedback.Domain;
global using TimeWarp.Architecture.Features.Feedback.Infrastructure;
global using TimeWarp.Architecture.Features.Settings.Infrastructure;
global using TimeWarp.Architecture.Payment;
global using TimeWarp.Architecture.Persistence.Migrations;
global using TimeWarp.Architecture.Testing;
global using TimeWarp.Foundation.Application.Exceptions;
global using TimeWarp.Foundation.Entities;
global using TimeWarp.Foundation.Types;
global using TimeWarp.Identity;
global using TimeWarp.X402;
