namespace NidaConnect.Core.Labels;

/// <summary>
/// What the tray icon shows instead of Nida's mosque: one short line such as "47", or two stacked lines such as
/// "15" over "42". A tray icon is a small square, so each line holds two or three characters. Value object.
/// </summary>
/// <param name="Top">The only line, or the upper one.</param>
/// <param name="Bottom">The lower line, or null for a single line.</param>
public sealed record TrayFigure(string Top, string? Bottom = null);
