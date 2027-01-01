#region Purpose
// Imports for the Resend mail adapter.
#endregion

global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Options;
global using TimeWarp.Modules;
global using System.Globalization;
global using System.Net;
global using System.Net.Http.Headers;
global using System.Security.Cryptography;
global using System.Text;
global using System.Text.Json;
global using System.Text.Json.Serialization;
global using Polly.Timeout;
