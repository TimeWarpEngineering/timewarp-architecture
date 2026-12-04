#region Purpose
// Project-wide using directives so individual files omit repeated imports.
#endregion

global using Microsoft.AspNetCore.Builder;
global using Microsoft.AspNetCore.HttpOverrides;
global using Microsoft.Extensions.Configuration;
global using System.Net;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Hosting;
global using TimeWarp.Foundation;
#if(web)
global using TimeWarp.Foundation.Configuration;
global using global::Yarp.ReverseProxy.Configuration;
#endif
