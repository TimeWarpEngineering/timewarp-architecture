#region Purpose
// Shared imports for the optional receiving adapter.
#endregion

global using System.Globalization;
global using System.Net;
global using System.Net.Http.Headers;
global using System.Net.Http.Json;
global using System.Security.Cryptography;
global using System.Text;
global using System.Text.Json;
global using System.Text.Json.Serialization;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Hosting;
global using Microsoft.Extensions.Logging;
global using Microsoft.Extensions.Options;
global using TimeWarp.Identity;
global using TimeWarp.Modules;
global using static TimeWarp.Mail.Inbound.InboundReplyTrust;
