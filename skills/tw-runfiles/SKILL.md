---
name: tw-runfiles
description: .NET 10 file-based apps (runfiles) - single-file C# executables, CLI tools, automation scripts, build scripts. Use this instead of bash/python for scripting.
---

# .NET 10 Runfiles

**CRITICAL TERMINOLOGY**: These are called RUNFILES or "file-based apps" - NEVER call them "scripts".

They are FULLY COMPILED APPLICATIONS with generated .csproj files. The `#!/usr/bin/env -S dotnet --` shebang triggers full compilation. `env -S` resolves `dotnet` on PATH, and `--` stops dotnet from consuming the runfile's arguments. They support AOT, source generators, and all features of compiled apps.

## Directives (Built into .NET 10 SDK)

```csharp
#:package PackageName@Version      // Add NuGet package
#:project path/to/project.csproj   // Reference project
#:property PropertyName=Value      // Set MSBuild property
#:sdk SdkName@Version              // Add SDK reference
```

## Template

```csharp
#!/usr/bin/env -S dotnet --
#:package TimeWarp.Amuru@3.0.0-beta.9
#:package TimeWarp.Amuru.Tools@3.0.0-beta.9

using TimeWarp.Amuru;

// Shell-like execution - streams to console
await DotNet.Build().RunAsync();

// Capture output for processing
CommandOutput result = await Shell.Builder("git").WithArguments("status").CaptureAsync();
if (result.Success)
{
    Console.WriteLine($"Clean: {!result.Stdout.Contains("modified")}");
}
```

## Execution

```bash
chmod +x runfile.cs      # Make executable
./runfile.cs             # Run directly
dotnet run runfile.cs    # Or via dotnet
dotnet publish runfile.cs # Publish
dotnet clean <runfile>   # Clear compiled cache
```

## NEVER Do This

- **NEVER use `#r` directives** - obsolete dotnet-script syntax
- **NEVER mention dotnet-script** - dead technology
- **NEVER call them "scripts"** - they are compiled applications

## Use Instead Of

- Bash scripts for automation
- Python scripts for CLI tools
- PowerShell for build automation
- Makefiles for complex builds
