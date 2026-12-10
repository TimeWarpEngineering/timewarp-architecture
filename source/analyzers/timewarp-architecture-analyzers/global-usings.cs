#region Purpose
// Project-wide using directives so individual files omit repeated imports.
#endregion

#region Design
// The System, System.Collections*, System.Linq, System.Text, System.Threading and
// Microsoft.CodeAnalysis* global usings come from the Ramani reader's own global-usings.cs
// (TimeWarp.Ramani.Classes.Generators.Sources, task 585), compiled into this project. Repeating
// them here is IDE0005.
#endregion

global using Microsoft.CodeAnalysis.Diagnostics;
global using System.Globalization;
global using System.Text.RegularExpressions;
global using TimeWarp.Architecture.Analyzers.Models;
global using TimeWarp.Ramani.Classes.Generators;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("timewarp-architecture-sourcegenerator-tests")]
