#region Purpose
// Project-wide using directives so individual files omit repeated imports.
#endregion

global using Aspire.Hosting;
global using Aspire.Hosting.ApplicationModel;
#if(web)
global using Microsoft.Extensions.DependencyInjection;
global using System.Collections.Concurrent;
global using System.Net;
#endif
global using System.Text.RegularExpressions;
global using TimeWarp.Architecture.Testing;
global using Microsoft.Extensions.Hosting;
global using Microsoft.Extensions.Logging;
global using OpenTelemetry.Metrics;
global using OpenTelemetry.Trace;
global using System.Reflection;
global using System.Text.Json;
global using TimeWarp.Foundation.Configuration;
global using YamlDotNet.RepresentationModel;
global using global::Aspire.Hosting.Testing;
