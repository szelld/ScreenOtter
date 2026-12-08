namespace ConfigurationEngine.Media;

using System.IO;

/// <summary>
/// Hordozható útvonalak (docs/configuration_engine/characters.md, "Útvonalak"): egy tallózott vagy régebben tárolt teljes
/// útvonal helyett az alkalmazás <c>assets</c> mappájához képest relatív útvonalat tárolunk, ha a kép ott is megvan. Így
/// a konfiguráció az exe-ből és bármelyik munkamappából ugyanazokat a képeket éri el, és nem függ attól, honnan
/// tallózták.
/// </summary>
public static class PortablePaths
{
    private const string AssetsSegment = "\\assets\\";

    /// <summary>
    /// A relatív alak, ha a <paramref name="path"/> az alkalmazás <paramref name="assetsDirectory"/> mappáján belül van,
    /// vagy egy (más helyen lévő, pl. a repó) <c>assets</c> mappán belül, és ugyanaz a fájl vagy mappa az alkalmazás
    /// <c>assets</c> mappájában is megvan. Különben <c>null</c>. A relatív útvonal elválasztója <c>/</c>.
    /// </summary>
    public static string? ToRelative(string path, string assetsDirectory)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
        {
            return null;
        }

        string full = Path.GetFullPath(path).TrimEnd('\\', '/');
        string assets = Path.GetFullPath(assetsDirectory).TrimEnd('\\', '/');
        if (full.StartsWith(assets + "\\", StringComparison.OrdinalIgnoreCase))
        {
            return full[(assets.Length + 1)..].Replace('\\', '/');
        }

        string normalized = full.Replace('/', '\\');
        int at = normalized.LastIndexOf(AssetsSegment, StringComparison.OrdinalIgnoreCase);
        if (at < 0)
        {
            return null;
        }

        string relative = normalized[(at + AssetsSegment.Length)..];
        string local = Path.Combine(assets, relative);
        return relative.Length > 0 && (Directory.Exists(local) || File.Exists(local)) ? relative.Replace('\\', '/') : null;
    }

    /// <summary>A tárolandó útvonal: a relatív alak, ha van (<see cref="ToRelative"/>), különben a teljes útvonal.</summary>
    public static string ToStored(string path, string assetsDirectory) => ToRelative(path, assetsDirectory) ?? path;
}
