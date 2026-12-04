using System.Globalization;
using NetSparkleUpdater.Interfaces;
using NidaConnect.Core.Diagnostics;

namespace NidaConnect.App.Updates;

/// <summary>Writes NetSparkle's messages to the app's log.</summary>
internal sealed class SparkleLog(ILog log) : ILogger
{
    public void PrintMessage(string message, params object[]? arguments) =>
        log.Info("updates: " + (arguments is { Length: > 0 } ? string.Format(CultureInfo.InvariantCulture, message, arguments) : message));
}
