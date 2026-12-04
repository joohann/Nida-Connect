using System.Globalization;
using NetSparkleUpdater;
using NidaConnect.Core.Configuration;
using NidaConnect.Core.Diagnostics;
using NidaConnect.Core.Localization;
using NidaConnect.Core.Updates;

namespace NidaConnect.App.Updates;

/// <summary>
/// Leads an update from the offer to the installer: shows the update window when the updater finds a version,
/// and on Install downloads, checks and installs it, showing progress and problems in the same window.
/// </summary>
internal sealed class UpdateFlow
{
    private readonly AppUpdater _updater;
    private readonly AppConfig _config;
    private readonly ILocalizer _l;
    private readonly ILog _log;
    private UpdateWindow? _window;
    private AppCastItem? _item;
    private bool _downloading;
    private bool _installing;

    public UpdateFlow(AppUpdater updater, AppConfig config, ILocalizer l, ILog log)
    {
        _updater = updater;
        _config = config;
        _l = l;
        _log = log;
        updater.Found += Offer;
    }

    private void Offer(AppCastItem item)
    {
        if (_downloading || _installing)
        {
            _window?.ShowCentered();
            return;
        }
        _item = item;
        if (_window is null)
        {
            _window = new UpdateWindow(_l, _l.T("update.windowTitle", _config.DisplayName));
            _window.SkipClicked += Skip;
            _window.LaterClicked += Later;
            _window.InstallClicked += Install;
            _window.Closed += (_, _) =>
            {
                if (_downloading)
                {
                    _updater.CancelDownload();
                }
                _window = null;
            };
        }
        _window.ShowOffer(Heading(item),
            Detail(item), ReleaseNotes.Parse(item.Description));
        _window.ShowCentered();
    }

    private string Heading(AppCastItem item) => _l.T("update.heading", _config.DisplayName, Version(item));

    private string Detail(AppCastItem item) => item.UpdateSize > 0
        ? _l.T("update.detail", _config.Version, Megabytes(item.UpdateSize))
        : _l.T("update.detailNoSize", _config.Version);

    private void Skip()
    {
        if (_item is not null)
        {
            _updater.Skip(_item);
        }
        _window?.Close();
    }

    private void Later()
    {
        if (_downloading)
        {
            _updater.CancelDownload();
        }
        _window?.Close();
    }

    private async void Install()
    {
        if (_item is not { } item || _window is not { } window || _downloading || _installing)
        {
            return;
        }
        window.ShowDownload(_l.T("update.downloading", Version(item)));
        _downloading = true;
        string? path;
        try
        {
            path = await _updater.Download(item, (received, total) =>
                _window?.ShowProgress(total > 0 ? (double)received / total : 0, _l.T("update.progress", Megabytes(received), Megabytes(total))));
        }
        catch (UpdateException e)
        {
            _log.Info($"updates: {e.Message} ({e.InnerException?.Message})");
            _window?.ShowProblem(Heading(item), Message(e.Problem));
            return;
        }
        finally
        {
            _downloading = false;
        }
        if (path is null || _window is null)
        {
            return;
        }
        _installing = true;
        _window.ShowInstalling(_l.T("update.installing", Version(item)), _l.T("update.installingDetail", _config.DisplayName));
        try
        {
            await _updater.Install(item, path);
        }
        catch (UpdateException e)
        {
            _installing = false;
            _log.Info($"updates: {e.Message}");
            _window?.ShowProblem(Heading(item), Message(e.Problem));
        }
    }

    private string Message(UpdateProblem problem) => _l.T(problem switch
    {
        UpdateProblem.Download => "update.problem.download",
        UpdateProblem.Signature => "update.problem.signature",
        _ => "update.problem.install",
    });

    private static string Version(AppCastItem item) => item.ShortVersion is { Length: > 0 } s ? s : item.Version ?? string.Empty;

    private static string Megabytes(long bytes) =>
        Math.Max(1, (int)Math.Round(bytes / 1_048_576.0)).ToString(CultureInfo.CurrentCulture);
}
