using Microsoft.UI.Text;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media.Imaging;
using NidaConnect.App.Common;
using NidaConnect.App.Interop;
using NidaConnect.Core.Localization;
using NidaConnect.Core.Updates;
using Windows.Foundation;
using Windows.Graphics;

namespace NidaConnect.App.Updates;

/// <summary>
/// The update window: the new version with its notes, then the download, in the style of the app's other windows.
/// Shows what <see cref="UpdateFlow"/> tells it and reports the buttons; it decides nothing itself.
/// </summary>
public sealed partial class UpdateWindow : Window
{
    private readonly ILocalizer _l;
    private bool _shown;

    internal UpdateWindow(ILocalizer l, string title)
    {
        _l = l;
        InitializeComponent();
        WindowIcon.Apply(this);
        SystemTitleBar.Apply(this);
        Title = title;
        if (File.Exists(WindowIcon.Picture))
        {
            Logo.Source = new BitmapImage(new Uri(WindowIcon.Picture));
        }
        SkipButton.Content = l.T("update.skip");
        LaterButton.Content = l.T("update.later");
        Root.FlowDirection = l.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsResizable = false;
            presenter.IsMaximizable = false;
        }
    }

    public event Action? SkipClicked;

    public event Action? LaterClicked;

    public event Action? InstallClicked;

    /// <summary>A new version: what it is, its size and its notes, with Skip, Later and Install.</summary>
    public void ShowOffer(string heading, string detail, IReadOnlyList<NotesBlock> notes)
    {
        ArgumentNullException.ThrowIfNull(notes);
        Heading.Text = heading;
        Detail.Text = detail;
        Notes.Children.Clear();
        foreach (var block in notes)
        {
            Notes.Children.Add(Paragraph(block));
        }
        NotesFrame.Visibility = notes.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        Progress.Visibility = Visibility.Collapsed;
        HideProblem();
        SkipButton.Visibility = Visibility.Visible;
        LaterButton.Visibility = Visibility.Visible;
        InstallButton.Visibility = Visibility.Visible;
        InstallButton.IsEnabled = true;
        InstallButton.Content = _l.T("update.install");
        Fit();
    }

    /// <summary>The download: a heading, a bar and how far it is; Later becomes Cancel.</summary>
    public void ShowDownload(string heading)
    {
        Heading.Text = heading;
        Progress.Visibility = Visibility.Visible;
        Bar.IsIndeterminate = true;
        ProgressText.Text = string.Empty;
        HideProblem();
        SkipButton.Visibility = Visibility.Collapsed;
        LaterButton.Content = _l.T("action.cancel");
        InstallButton.IsEnabled = false;
        Fit();
    }

    public void ShowProgress(double fraction, string text)
    {
        Bar.IsIndeterminate = false;
        Bar.Value = Math.Clamp(fraction, 0, 1);
        ProgressText.Text = text;
    }

    /// <summary>The installer is about to run: the app closes in a moment.</summary>
    public void ShowInstalling(string heading, string detail)
    {
        Heading.Text = heading;
        Detail.Text = detail;
        Bar.IsIndeterminate = true;
        ProgressText.Text = string.Empty;
        LaterButton.Visibility = Visibility.Collapsed;
        InstallButton.IsEnabled = false;
        Fit();
    }

    /// <summary>Something went wrong: the offer's heading again, the message, with Later to close and Try again.</summary>
    public void ShowProblem(string heading, string message)
    {
        Heading.Text = heading;
        Progress.Visibility = Visibility.Collapsed;
        Problem.Message = message;
        Problem.IsOpen = true;
        Problem.Visibility = Visibility.Visible;
        LaterButton.Visibility = Visibility.Visible;
        LaterButton.Content = _l.T("update.later");
        InstallButton.IsEnabled = true;
        InstallButton.Content = _l.T("action.retry");
        Fit();
    }

    /// <summary>Shows the window centred on the screen, sized to its content, or brings it to the front.</summary>
    public void ShowCentered()
    {
        Activate();
        _shown = true;
        Fit();
        var work = DisplayArea.Primary.WorkArea;
        var size = AppWindow.Size;
        AppWindow.Move(new PointInt32(work.X + (work.Width - size.Width) / 2, work.Y + (work.Height - size.Height) / 2));
    }

    /// <summary>
    /// Sizes the window to its content, keeping its top left corner: each step shows other parts (the progress bar,
    /// a problem), and the buttons must stay in view.
    /// </summary>
    private void Fit()
    {
        if (!_shown)
        {
            return;
        }
        var scale = NativeMethods.GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(this)) / 96.0;
        Root.Measure(new Size(Root.Width, double.PositiveInfinity));
        AppWindow.ResizeClient(new SizeInt32((int)Math.Ceiling(Root.Width * scale), (int)Math.Ceiling(Root.DesiredSize.Height * scale)));
    }

    // A closed InfoBar still takes the panel's spacing; collapsed it takes nothing.
    private void HideProblem()
    {
        Problem.IsOpen = false;
        Problem.Visibility = Visibility.Collapsed;
    }

    private static RichTextBlock Paragraph(NotesBlock block)
    {
        var paragraph = new Paragraph();
        if (block.Kind == NotesBlockKind.Item)
        {
            paragraph.Inlines.Add(new Run { Text = "•  " });
        }
        foreach (var run in block.Runs)
        {
            var text = new Run { Text = run.Text };
            if (run.Bold)
            {
                text.FontWeight = FontWeights.SemiBold;
            }
            paragraph.Inlines.Add(text);
        }
        var view = new RichTextBlock { TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = false };
        if (block.Kind == NotesBlockKind.Heading)
        {
            view.FontWeight = FontWeights.SemiBold;
            view.FontSize = 15;
            view.Margin = new Thickness(0, 6, 0, 0);
        }
        else if (block.Kind == NotesBlockKind.Item)
        {
            // Wrapped lines line up with the text, not with the bullet.
            paragraph.TextIndent = -12;
            view.Padding = new Thickness(12, 0, 0, 0);
        }
        view.Blocks.Add(paragraph);
        return view;
    }

    private void OnSkip(object sender, RoutedEventArgs e) => SkipClicked?.Invoke();

    private void OnLater(object sender, RoutedEventArgs e) => LaterClicked?.Invoke();

    private void OnInstall(object sender, RoutedEventArgs e) => InstallClicked?.Invoke();
}
