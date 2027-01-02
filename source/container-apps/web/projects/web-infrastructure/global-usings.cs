#region Purpose
// Project-wide using directives so individual files omit repeated imports.
#endregion

#region Design
// EF + FluentValidation only when postgres ships: without the flag, infrastructure is in-memory
// modules only (no entity configs), so these globals become IDE0005 (template smoke no-postgres).
// Monorepo dogfood: DefineConstants postgres in web-infrastructure.csproj (TWA0010). Template
// engine strips this block when the postgres flag is false.
#endregion
#if(postgres)
global using TimeWarp.Mail;
global using FluentValidation;
global using Microsoft.EntityFrameworkCore;
global using Microsoft.EntityFrameworkCore.ChangeTracking;
global using Microsoft.EntityFrameworkCore.Metadata.Builders;
global using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
global using System.Text.Json;
#endif
global using Azure.Storage.Blobs.Specialized;
global using Azure.Storage.Blobs.Models;
global using Azure.Storage.Blobs;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using TimeWarp.Architecture.Authorization;
global using TimeWarp.Identity;
global using TimeWarp.Modules;
global using System.Collections.Concurrent;
global using System.Security.Cryptography;
global using TimeWarp.Architecture.Abstractions;
global using TimeWarp.Architecture.Features.Admin.Roles.Application;
global using TimeWarp.Architecture.Features.AgentChats;
global using TimeWarp.Architecture.Features.AgentLinks.Application;
global using TimeWarp.Architecture.Features.Identity.Application;
global using TimeWarp.Architecture.Features.Profiles.Application;
#if(postgres)
global using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
global using Microsoft.AspNetCore.DataProtection;
global using Microsoft.EntityFrameworkCore.Design;
global using Microsoft.EntityFrameworkCore.Infrastructure;
global using Microsoft.EntityFrameworkCore.Migrations;
global using Microsoft.EntityFrameworkCore.Metadata;
global using Microsoft.EntityFrameworkCore.Migrations.Operations;
global using Microsoft.EntityFrameworkCore.Storage;
global using Microsoft.Extensions.Logging;
global using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
global using System.Globalization;
global using TimeWarp.Architecture.Features.Admin.Jobs;
global using TimeWarp.Architecture.Features.Admin.Roles;
global using TimeWarp.Architecture.Features.Admin.Roles.Domain;
global using TimeWarp.Architecture.Features.AgentLinks.Domain;
global using TimeWarp.Architecture.Blobs;
global using TimeWarp.Architecture.Features.Feedback.Application;
global using TimeWarp.Architecture.Features.Feedback.Domain;
global using TimeWarp.Architecture.Features.Feedback.Infrastructure;
global using TimeWarp.Architecture.Features.Profiles.Domain;
global using TimeWarp.Architecture.Features.Profiles.Infrastructure;
global using TimeWarp.Architecture.Persistence;
global using TimeWarp.Architecture.Secrets;
global using TimeWarp.Foundation.Entities;
global using TimeWarp.Foundation.Persistence;
global using TimeWarp.Architecture.Features;
global using TimeWarp.Architecture.Payment;
global using TimeWarp.X402;
#endif
