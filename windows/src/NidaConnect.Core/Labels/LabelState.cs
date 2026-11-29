namespace NidaConnect.Core.Labels;

/// <summary>What the label in the taskbar and the tray icon show at one moment. Value object.</summary>
/// <param name="ShowLabel">False in the icon style: only the tray icon shows.</param>
/// <param name="Text">The label in one line, such as "Asr 47:09": the tray tooltip.</param>
/// <param name="Lines">The label as the taskbar shows it, in one or two lines.</param>
/// <param name="HideColons">Draw the colons transparent for the blink, so the width stays the same.</param>
/// <param name="Dimmed">Draw the gold label lighter, for its pulse.</param>
/// <param name="Figure">What the tray icon shows instead of the mosque when the label cannot be in the taskbar, or null for the mosque.</param>
public sealed record LabelState(bool ShowLabel, string Text, LabelLines Lines, LabelTone Tone, bool ShowMoon, bool HideColons, bool Dimmed, TrayFigure? Figure);
