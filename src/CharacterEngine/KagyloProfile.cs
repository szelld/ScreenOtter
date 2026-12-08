namespace CharacterEngine;

using System.IO;
using ConfigurationEngine;
using ConfigurationEngine.Media;
using ConfigurationEngine.Model;
using MonkeyStack.Core.Character;

/// <summary>
/// A vidrás alkalmazás (ezen az ágon az egyetlen exe, docs/single_exe.md) saját adatbázisának beállítása induláskor:
/// <list type="number">
///   <item>Új adatbázisnál a vidra az alapértelmezett: a Kagyló karakter aktív, a vidrás overlay-ek és minden akció
///   bekapcsolva (a szállított alapértelmezés Mangó, ezt a közös migrációk nem változtatják meg).</item>
///   <item>Minden indításkor: a repó <c>assets</c> mappájába mutató abszolút útvonalakat az alkalmazás saját (az exe-be
///   csomagolt) képeire mutató relatív útvonalra cseréli, ha ott ugyanaz a kép megvan. Így az exe nem függ a repótól: ha
///   az abszolút útvonal nem olvasható, a karakter a beépített alapra (Mangóra) váltana vissza.</item>
/// </list>
/// A konfigurációs ablakkal azonos módon, a <see cref="IConfigurationEditor"/>-on át ment, így a futó konfiguráció a
/// mentés után újraindítás nélkül frissül (Component Configurator).
/// </summary>
public static class KagyloProfile
{
    /// <summary>Mangó overlay-ének útvonala → a vidrás megfelelőé (docs/configuration_engine/kagylo.md, "Overlay-ek").</summary>
    private static readonly Dictionary<string, string> OverlayReplacements = new(StringComparer.OrdinalIgnoreCase)
    {
        ["characters/mango/overlays/kis_tuz"] = "characters/kagylo/overlays/goz",
        ["characters/mango/overlays/bananhejak"] = "characters/kagylo/overlays/kagylokupac",
        ["characters/mango/overlays/halosapka"] = "characters/kagylo/overlays/hinarpokroc",
        ["characters/mango/overlays/zzz"] = "characters/kagylo/overlays/buborekok",
        ["characters/mango/overlays/unatkozas"] = "characters/kagylo/overlays/tengericsillag",
    };

    /// <summary>
    /// Elvégzi a beállítást, és ha változott valami, ment.
    /// </summary>
    /// <param name="editor">A konfiguráció szerkesztője (a futó <see cref="ConfigurationService"/>).</param>
    /// <param name="newDatabase">Az adatbázis most jött létre (az indítás előtt nem létezett).</param>
    /// <param name="assetsDirectory">Az alkalmazás saját képeinek mappája.</param>
    /// <returns>Igaz, ha mentett.</returns>
    public static async Task<bool> ApplyAsync(IConfigurationEditor editor, bool newDatabase, string assetsDirectory)
    {
        ArgumentNullException.ThrowIfNull(editor);
        var data = (await editor.LoadAsync().ConfigureAwait(false)).Data;

        bool changed = MakePathsPortable(data, assetsDirectory);
        if (newDatabase)
        {
            changed |= UseKagylo(data);
        }

        if (changed)
        {
            await editor.SaveAsync(data).ConfigureAwait(false);
        }

        return changed;
    }

    /// <summary>
    /// A repó <c>assets</c> mappájába mutató abszolút útvonalak cseréje relatívra, ha a kép az alkalmazás saját
    /// <c>assets</c> mappájában is megvan.
    /// </summary>
    public static bool MakePathsPortable(ConfigurationData data, string assetsDirectory)
    {
        bool changed = false;
        foreach (var source in data.AnimationSources)
        {
            if (Path.IsPathFullyQualified(source.Path) && PortablePaths.ToRelative(source.Path, assetsDirectory) is { } relative)
            {
                source.Path = relative;
                changed = true;
            }
        }

        return changed;
    }

    /// <summary>A vidra mint alapértelmezett karakter: a Kagyló karakter aktív, vidrás overlay-ek, akciók bekapcsolva.</summary>
    internal static bool UseKagylo(ConfigurationData data)
    {
        bool changed = false;
        if (data.Characters.FirstOrDefault(c => c.Id == KagyloDefaults.KagyloCharacterId) is { } kagylo &&
            data.Character.ActiveCharacterId != kagylo.Id)
        {
            data.Character.ActiveCharacterId = kagylo.Id;
            changed = true;
        }

        foreach (var rule in data.BehaviorRules)
        {
            if (data.AnimationSources.FirstOrDefault(s => s.Id == rule.AnimationSourceId) is { } current &&
                OverlayReplacements.TryGetValue(current.Path, out var replacement) && FindByPath(data, replacement) is { } otter)
            {
                rule.AnimationSourceId = otter.Id;
                changed = true;
            }
        }

        foreach (var action in data.CharacterActions.Where(a => !a.IsEnabled))
        {
            action.IsEnabled = true;
            changed = true;
        }

        return changed;
    }

    private static AnimationSource? FindByPath(ConfigurationData data, string path) =>
        data.AnimationSources.FirstOrDefault(s => string.Equals(s.Path, path, StringComparison.OrdinalIgnoreCase));
}
