namespace NidaConnect.Core.Labels;

/// <summary>
/// The label in the taskbar in two lines, like the taskbar clock beside it: the prayer's name over its time or
/// countdown, such as "Asr" over "47:09". One line when there is nothing to put under it, such as "47:09" in the
/// compact style or the name on the gold label. Value object.
/// </summary>
/// <param name="Top">The only line, or the upper one.</param>
/// <param name="Bottom">The lower line, or null for a single line.</param>
public sealed record LabelLines(string Top, string? Bottom = null);
