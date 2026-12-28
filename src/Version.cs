using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

[assembly: AssemblyTitle("Display")]
[assembly: AssemblyProduct("Motorized Laptop Display Control")]
[assembly: AssemblyDescription("Controls a motorized laptop display")]
[assembly: AssemblyCopyright("Copyright (c) 2026 mpotthar, MIT License")]
[assembly: AssemblyVersion("2.1.0.0")]
[assembly: AssemblyFileVersion("2.1.0.0")]
[assembly: ComVisible(false)]

// Without this .NET falls back to old behavior, for example blurry on a second screen.
[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

// Load Windows libraries only from the system folder, never from the folder of the app (for example "Downloads").
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
