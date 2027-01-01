#region Purpose
// Shared imports for inbound trust, storage and host composition.
#endregion

global using System.Security.Cryptography;
global using System.Text;
global using System.Text.Json;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using MimeKit;
global using TimeWarp.Identity;
global using TimeWarp.Modules;
global using static TimeWarp.Mail.Inbound.InboundReplyTrust;
#if postgres
global using Npgsql;
#endif
global using Microsoft.Extensions.Hosting;
