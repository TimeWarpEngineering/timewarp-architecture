#region Purpose
// Global usings for the convention-analyzers assembly.
#endregion

global using Microsoft.CodeAnalysis;
global using Microsoft.CodeAnalysis.CSharp;
global using Microsoft.CodeAnalysis.CSharp.Syntax;
global using Microsoft.CodeAnalysis.Diagnostics;
global using Microsoft.CodeAnalysis.Text;
global using System.Collections.Immutable;
global using System.IO;
global using System.Linq;
global using System.Runtime.CompilerServices;
global using Microsoft.CodeAnalysis.Operations;
global using System.Collections.Concurrent;
global using System.Collections.Generic;
global using System.Text.Json;
global using System.Text.RegularExpressions;
global using System.Threading;

[assembly: InternalsVisibleTo("timewarp-architecture-analyzers-tests")]
