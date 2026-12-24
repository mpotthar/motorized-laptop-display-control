using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

[assembly: AssemblyTitle("Display")]
[assembly: AssemblyProduct("Motorized Laptop Display Control")]
[assembly: AssemblyDescription("Steuert ein motorisiertes Notebook-Display")]
[assembly: AssemblyCopyright("Copyright (c) 2026 mpotthar, MIT-Lizenz")]
[assembly: AssemblyVersion("2.0.2.0")]
[assembly: AssemblyFileVersion("2.0.2.0")]
[assembly: ComVisible(false)]

// Ohne diese Angabe schaltet .NET auf altes Verhalten zurück, zum Beispiel unscharf auf einem zweiten Bildschirm.
[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

// Windows-Bibliotheken nur aus dem Systemordner laden, nie aus dem Ordner der App (zum Beispiel „Downloads“).
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
