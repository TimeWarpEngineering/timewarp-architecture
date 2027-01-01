#region Purpose
// Imports shared by the adapter test project and standalone runfile.
#endregion

global using System.Globalization;
global using System.Net;
global using System.Security.Cryptography;
global using System.Text;
global using System.Text.Json;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Options;
global using MimeKit;
global using Shouldly;
global using TimeWarp.Mail;
global using TimeWarp.Mail.Resend;
global using TimeWarp.Mail.Smtp;
global using static TimeWarp.Jaribu.TestRunner;
