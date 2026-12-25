#region Purpose
// Project-wide using directives so individual files omit repeated imports.
#endregion

global using Shouldly;
global using TimeWarp.Mediator;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.AspNetCore.Builder;
#if(web)
global using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
#endif
global using Microsoft.AspNetCore.Hosting;
global using Microsoft.Extensions.Hosting;
global using Microsoft.Extensions.Configuration;
global using System.Diagnostics.CodeAnalysis;
global using System.Net;
global using System.Net.Http;
global using System.Reflection;
global using System.Text.Json;

global using TimeWarp.Foundation.Features;
#if(web)
global using TimeWarp.Architecture.Services;
#endif
global using TimeWarp.Foundation.Types;

global using TimeWarp.Foundation;
global using TimeWarp.Foundation.Configuration;
global using Docker.DotNet;
global using DotNet.Testcontainers.Containers;
global using FluentValidation;
global using Microsoft.Extensions.Configuration.Json;
global using OneOf;
global using System.Data.Common;
global using System.Linq.Expressions;
global using System.Net.Http.Headers;
global using System.Net.Sockets;
global using System.Text;
global using Testcontainers.PostgreSql;
global using TimeWarp.Identity;
#if(postgres && web)
global using Microsoft.EntityFrameworkCore;
global using Npgsql;
global using TimeWarp.Architecture.Persistence;
#endif
#if(web)
global using System.Globalization;
global using System.Numerics;
global using System.Security.Cryptography;
global using System.Text.Json.Nodes;
global using System.Text.RegularExpressions;
global using TimeWarp.X402;
global using TimeWarp.Architecture.Abuse;
global using TimeWarp.Architecture.Authorization;
#endif
#if(web && yarp)
global using global::Yarp.ReverseProxy.Configuration;
#endif
