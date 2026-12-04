using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using NetSparkleUpdater;
using NetSparkleUpdater.Configurations;
using NetSparkleUpdater.Enums;
using NetSparkleUpdater.Events;
using NetSparkleUpdater.SignatureVerifiers;
using NidaConnect.Core.Configuration;
using NidaConnect.Core.Diagnostics;
using NidaConnect.Core.Updates;

namespace NidaConnect.App.Updates;

/// <summary>
/// Finds, downloads and installs updates with NetSparkle, without its windows: the app shows its own. Reads the
/// signed appcast from the GitHub repository (the appcast itself is signed too, in appcast.xml.signature), checks
/// the installer's EdDSA signature and runs it silently; the installer starts the app again. Without a repository
/// or public key in config.json nothing is checked.
/// </summary>
internal sealed class AppUpdater : IDisposable
{
    /// <summary>How often the timer looks whether an automatic check is due.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromMinutes(30);

    /// <summary>The first automatic check waits a little, so it does not slow down starting the app.</summary>
    private static readonly TimeSpan FirstCheck = TimeSpan.FromMinutes(1);

    private readonly AppConfig _config;
    private readonly DispatcherQueue _dispatcher;
    private readonly ILog _log;
    private readonly SparkleUpdater? _sparkle;
    private readonly ArchitectureAppCast? _appCast;
    private readonly TimeSpan _interval;
    private DispatcherQueueTimer? _timer;
    private bool _automatic;
    private bool _checking;

    public AppUpdater(AppConfig config, string dataFolder, DispatcherQueue dispatcher, ILog log)
    {
        _config = config;
        _dispatcher = dispatcher;
        _log = log;
        _interval = TimeSpan.FromSeconds(Math.Max(3600, config.Update.CheckSeconds));
        if (!config.UpdatesEnabled)
        {
            log.Info("updates: off, no repository or key in config.json");
            return;
        }
        var verifier = new Ed25519Checker(SecurityMode.Strict, config.Update.PublicKey);
        if (!verifier.HasValidKeyInformation())
        {
            log.Info("updates: off, the public key is not valid");
            return;
        }
        var logger = new SparkleLog(log);
        _appCast = new ArchitectureAppCast(logger);
        _sparkle = new SparkleUpdater(config.FeedUrl, verifier)
        {
            UIFactory = null,
            LogWriter = logger,
            AppCastGenerator = _appCast,
            Configuration = new JSONConfiguration(new AppDetails(config), Path.Combine(dataFolder, "updates.json")),
            // The installer starts the app again itself, also after a silent install.
            RelaunchAfterUpdate = false,
            // Name the download after our link (NidaConnect-<version>-setup-<arch>.exe): GitHub forwards downloads to
            // storage with a random name without .exe, which Windows would not run.
            CheckServerFileName = false,
        };
        _sparkle.CloseApplication += () => dispatcher.TryEnqueue(() => Application.Current.Exit());
    }

    /// <summary>A newer version was found; raised on the UI thread.</summary>
    public event Action<AppCastItem>? Found;

    public bool IsEnabled => _sparkle is not null;

    public void Start(bool automatic)
    {
        _automatic = automatic;
        if (_sparkle is null)
        {
            return;
        }
        _timer = _dispatcher.CreateTimer();
        _timer.Interval = FirstCheck;
        _timer.Tick += async (timer, _) =>
        {
            timer.Interval = Tick;
            await CheckIfDue();
        };
        _timer.Start();
        _log.Info($"updates: checking {_config.FeedUrl} for {ArchitectureAppCast.ThisPlatform}, automatic {automatic}");
    }

    public void SetAutomatic(bool automatic) => _automatic = automatic;

    /// <summary>Checks now, also for a version the user skipped, and shows the update window when there is one.</summary>
    public async Task<UpdateCheckResult> CheckNow()
    {
        if (_sparkle is null)
        {
            return UpdateCheckResult.Off;
        }
        var result = await Check(ignoreSkipped: true);
        return result switch
        {
            UpdateStatus.UpdateAvailable => UpdateCheckResult.Available,
            UpdateStatus.UpdateNotAvailable or UpdateStatus.UserSkipped => UpdateCheckResult.UpToDate,
            _ => UpdateCheckResult.Failed,
        };
    }

    /// <summary>Remembers not to offer this version again by itself; "Check now" still shows it.</summary>
    public void Skip(AppCastItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (_sparkle is not null && item.Version is not null)
        {
            _sparkle.Configuration.SetVersionToSkip(item.Version);
            _log.Info($"updates: skipping {item.Version}");
        }
    }

    /// <summary>
    /// Downloads the installer and checks its signature. Reports the bytes received and the total on the UI thread.
    /// Gives the path of the checked installer, or null when the download was cancelled.
    /// </summary>
    public async Task<string?> Download(AppCastItem item, Action<long, long> progress)
    {
        ArgumentNullException.ThrowIfNull(item);
        var sparkle = _sparkle ?? throw new InvalidOperationException("Updates are off.");
        var done = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnProgress(object sender, AppCastItem _, ItemDownloadProgressEventArgs e) =>
            _dispatcher.TryEnqueue(() => progress(e.BytesReceived, e.TotalBytesToReceive > 0 ? e.TotalBytesToReceive : item.UpdateSize));
        void OnFinished(AppCastItem _, string path) => done.TrySetResult(path);
        void OnCanceled(AppCastItem _, string path) => done.TrySetResult(null);
        void OnError(AppCastItem _, string? path, Exception e) => done.TrySetException(new UpdateException(UpdateProblem.Download, e));
        void OnCorrupt(AppCastItem _, string path) => done.TrySetException(new UpdateException(UpdateProblem.Signature));
        sparkle.DownloadMadeProgress += OnProgress;
        sparkle.DownloadFinished += OnFinished;
        sparkle.DownloadCanceled += OnCanceled;
        sparkle.DownloadHadError += OnError;
        sparkle.DownloadedFileIsCorrupt += OnCorrupt;
        try
        {
            _log.Info($"updates: downloading {item.Version}");
            await sparkle.InitAndBeginDownload(item);
            return await done.Task;
        }
        finally
        {
            sparkle.DownloadMadeProgress -= OnProgress;
            sparkle.DownloadFinished -= OnFinished;
            sparkle.DownloadCanceled -= OnCanceled;
            sparkle.DownloadHadError -= OnError;
            sparkle.DownloadedFileIsCorrupt -= OnCorrupt;
        }
    }

    public void CancelDownload() => _sparkle?.CancelFileDownload();

    /// <summary>
    /// Runs the downloaded installer silently once the app has quit, and quits the app. Throws when the installer
    /// cannot be run, for instance when its signature no longer checks out.
    /// </summary>
    public async Task Install(AppCastItem item, string path)
    {
        ArgumentNullException.ThrowIfNull(item);
        var sparkle = _sparkle ?? throw new InvalidOperationException("Updates are off.");
        // The installer runs after the app has quit; one that cannot run would leave the user without the app.
        if (!string.Equals(Path.GetExtension(path), ".exe", StringComparison.OrdinalIgnoreCase))
        {
            _log.Info($"updates: not installing {Path.GetFileName(path)}, not an .exe");
            throw new UpdateException(UpdateProblem.Install);
        }
        UpdateProblem? problem = null;
        bool OnFailed(InstallUpdateFailureReason reason, string? _)
        {
            problem = reason == InstallUpdateFailureReason.InvalidSignature ? UpdateProblem.Signature : UpdateProblem.Install;
            return true;
        }
        sparkle.InstallUpdateFailed += OnFailed;
        try
        {
            sparkle.CustomInstallerArguments = _appCast!.ArgumentsFor(item.DownloadLink);
            _log.Info($"updates: installing {item.Version}");
            await sparkle.InstallUpdate(item, path);
        }
        finally
        {
            sparkle.InstallUpdateFailed -= OnFailed;
        }
        if (problem is { } p)
        {
            throw new UpdateException(p);
        }
    }

    public void Dispose()
    {
        _timer?.Stop();
        _sparkle?.Dispose();
    }

    private async Task CheckIfDue()
    {
        if (_sparkle is null || !_automatic || DateTime.Now - _sparkle.Configuration.LastCheckTime < _interval)
        {
            return;
        }
        await Check(ignoreSkipped: false);
    }

    private async Task<UpdateStatus> Check(bool ignoreSkipped)
    {
        if (_sparkle is null || _checking)
        {
            return UpdateStatus.CouldNotDetermine;
        }
        _checking = true;
        try
        {
            var info = await _sparkle.CheckForUpdatesQuietly(ignoreSkipped);
            _sparkle.Configuration.TouchCheckTime();
            _log.Info($"updates: check {(ignoreSkipped ? "by hand" : "automatic")}, {info.Status}");
            if (info.Status == UpdateStatus.UpdateAvailable && info.Updates.Count > 0)
            {
                var newest = info.Updates[0];
                _dispatcher.TryEnqueue(() => Found?.Invoke(newest));
            }
            return info.Status;
        }
        catch (Exception e) when (e is HttpRequestException or IOException or InvalidOperationException or System.Xml.XmlException)
        {
            _log.Info($"updates: check failed, {e.GetType().Name}: {e.Message}");
            return UpdateStatus.CouldNotDetermine;
        }
        finally
        {
            _checking = false;
        }
    }
}

/// <summary>What went wrong with an update, for the message in the update window.</summary>
internal enum UpdateProblem
{
    Download,
    Signature,
    Install,
}

/// <summary>An update could not be downloaded, checked or installed.</summary>
internal sealed class UpdateException : Exception
{
    public UpdateException()
    {
    }

    public UpdateException(string message)
        : base(message)
    {
    }

    public UpdateException(string message, Exception inner)
        : base(message, inner)
    {
    }

    public UpdateException(UpdateProblem problem, Exception? inner = null)
        : base($"Update failed: {problem}", inner) => Problem = problem;

    public UpdateProblem Problem { get; } = UpdateProblem.Install;
}
