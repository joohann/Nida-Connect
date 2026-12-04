using NetSparkleUpdater.Interfaces;
using NidaConnect.Core.Configuration;

namespace NidaConnect.App.Updates;

/// <summary>Tells NetSparkle the app's name and version from config.json, not from the assembly.</summary>
internal sealed class AppDetails(AppConfig config) : IAssemblyAccessor
{
    public string AssemblyCompany => config.DisplayName;

    public string AssemblyCopyright => string.Empty;

    public string AssemblyDescription => string.Empty;

    public string AssemblyTitle => config.DisplayName;

    public string AssemblyProduct => config.DisplayName;

    public string AssemblyVersion => config.Version;
}
