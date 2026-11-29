using System.Diagnostics;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using NidaConnect.App.Label;
using NidaConnect.Core.Configuration;
using NidaConnect.Core.Localization;
using NidaConnect.Core.Support;
using Windows.UI;

namespace NidaConnect.App.Settings;

/// <summary>
/// The foot of the settings, as in the Nida integration: "Support the developer" in Nida's gold, with the name and
/// version under it. A click first explains that PayPal opens in the browser; only Continue opens the donate page.
/// The links come from the config, and only absolute https links are opened.
/// </summary>
internal sealed class DonateFooter(SupportConfig support, ILocalizer l)
{
    private static readonly SolidColorBrush Gold = new(LabelPalette.Gold);
    private static readonly SolidColorBrush GoldInk = new(LabelPalette.GoldInk);

    public FrameworkElement Create(string nameAndVersion)
    {
        var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 20, 0, 0), Spacing = 6 };
        if (SafeLink.IsOpenable(support.DonateUrl))
        {
            var button = Outlined(Label("\uEB51", l.T("donate.button")));
            button.HorizontalAlignment = HorizontalAlignment.Center;
            button.Click += async (_, _) => await ConfirmAsync(button.XamlRoot);
            panel.Children.Add(button);
        }
        panel.Children.Add(new TextBlock
        {
            Text = nameAndVersion,
            HorizontalAlignment = HorizontalAlignment.Center,
            Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"],
            Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
        });
        return panel;
    }

    private async Task ConfirmAsync(XamlRoot root)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = root,
            Title = l.T("donate.button"),
            FlowDirection = l.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
        };
        var body = new StackPanel { Spacing = 12, MaxWidth = 420 };
        body.Children.Add(new TextBlock { Text = l.T("donate.redirect"), TextWrapping = TextWrapping.Wrap });
        body.Children.Add(new TextBlock
        {
            Text = l.T("donate.note"),
            TextWrapping = TextWrapping.Wrap,
            Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"],
            Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
        });

        var buttons = new Grid { ColumnSpacing = 12, Margin = new Thickness(0, 8, 0, 0) };
        buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var go = Filled(l.T("donate.continue"));
        go.Click += (_, _) =>
        {
            Open(support.DonateUrl);
            dialog.Hide();
        };
        var cancel = Outlined(l.T("action.cancel"));
        cancel.Click += (_, _) => dialog.Hide();
        Grid.SetColumn(cancel, 1);
        buttons.Children.Add(go);
        buttons.Children.Add(cancel);
        if (SafeLink.IsOpenable(support.ContactUrl))
        {
            var contact = Outlined(Label("\uE715", l.T("donate.contact")));
            contact.HorizontalAlignment = HorizontalAlignment.Right;
            contact.Click += (_, _) => Open(support.ContactUrl);
            Grid.SetColumn(contact, 2);
            buttons.Children.Add(contact);
        }
        body.Children.Add(buttons);
        dialog.Content = body;
        await dialog.ShowAsync();
    }

    private static void Open(Uri uri)
    {
        if (SafeLink.IsOpenable(uri))
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
    }

    private static StackPanel Label(string glyph, string text)
    {
        var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        content.Children.Add(new FontIcon { Glyph = glyph, FontSize = 14, Foreground = Gold });
        content.Children.Add(new TextBlock { Text = text });
        return content;
    }

    /// <summary>A gold outline with the normal text colour, readable on light and dark backgrounds.</summary>
    private static Button Outlined(object content)
    {
        var button = new Button { Content = content, BorderThickness = new Thickness(1) };
        var hover = new SolidColorBrush(Color.FromArgb(0x24, LabelPalette.Gold.R, LabelPalette.Gold.G, LabelPalette.Gold.B));
        var pressed = new SolidColorBrush(Color.FromArgb(0x40, LabelPalette.Gold.R, LabelPalette.Gold.G, LabelPalette.Gold.B));
        button.Resources["ButtonBackground"] = new SolidColorBrush(Colors.Transparent);
        button.Resources["ButtonBackgroundPointerOver"] = hover;
        button.Resources["ButtonBackgroundPressed"] = pressed;
        button.Resources["ButtonBorderBrush"] = Gold;
        button.Resources["ButtonBorderBrushPointerOver"] = Gold;
        button.Resources["ButtonBorderBrushPressed"] = Gold;
        return button;
    }

    /// <summary>Gold with its dark ink, for the one action that leaves the app.</summary>
    private static Button Filled(string text)
    {
        var button = new Button { Content = text };
        var hover = new SolidColorBrush(Color.FromArgb(0xFF, 0xF9, 0xD5, 0x7A));
        var pressed = new SolidColorBrush(Color.FromArgb(0xFF, 0xE8, 0xBC, 0x4E));
        button.Resources["ButtonBackground"] = Gold;
        button.Resources["ButtonBackgroundPointerOver"] = hover;
        button.Resources["ButtonBackgroundPressed"] = pressed;
        button.Resources["ButtonForeground"] = GoldInk;
        button.Resources["ButtonForegroundPointerOver"] = GoldInk;
        button.Resources["ButtonForegroundPressed"] = GoldInk;
        button.Resources["ButtonBorderBrush"] = Gold;
        button.Resources["ButtonBorderBrushPointerOver"] = hover;
        button.Resources["ButtonBorderBrushPressed"] = pressed;
        return button;
    }
}
