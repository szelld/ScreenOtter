namespace CharacterEngine;

using System.IO;
using ConfigurationEngine;
using ConfigurationEngine.Model;
using MonkeyStack.Core.Character;

/// <summary>
/// A vidrás alkalmazás (ezen az ágon az egyetlen exe, docs/single_exe.md) saját adatbázisának beállítása induláskor:
/// <list type="number">
///   <item>Új adatbázisnál a vidra az alapértelmezett: Kagyló v2 mozgásképei, a vidrás overlay-ek és minden akció bekapcsolva
///   (a szállított alapértelmezés Mangó, ezt a közös migrációk nem változtatják meg).</item>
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
        ["overlays/kis_tuz"] = "characters/kagylo/overlays/goz",
        ["overlays/bananhejak"] = "characters/kagylo/overlays/kagylokupac",
        ["overlays/halosapka"] = "characters/kagylo/overlays/hinarpokroc",
        ["overlays/zzz"] = "characters/kagylo/overlays/buborekok",
        ["overlays/unatkozas"] = "characters/kagylo/overlays/tengericsillag",
    };

    private static readonly Dictionary<MovementState, string> MovementPaths = new()
    {
        [MovementState.Idle] = "characters/kagylo/v2/idle",
        [MovementState.Walking] = "characters/kagylo/v2/walking",
        [MovementState.Falling] = "characters/kagylo/v2/falling",
        [MovementState.Dragging] = "characters/kagylo/v2/dragging",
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
            if (!Path.IsPathFullyQualified(source.Path))
            {
                continue;
            }

            string normalized = source.Path.Replace('/', '\\');
            int at = normalized.LastIndexOf("\\assets\\", StringComparison.OrdinalIgnoreCase);
            if (at < 0)
            {
                continue;
            }

            string relative = normalized[(at + "\\assets\\".Length)..].TrimEnd('\\');
            string local = Path.Combine(assetsDirectory, relative);
            if (relative.Length > 0 && (Directory.Exists(local) || File.Exists(local)))
            {
                source.Path = relative.Replace('\\', '/');
                changed = true;
            }
        }

        return changed;
    }

    /// <summary>A vidra mint alapértelmezett karakter: mozgásképek, overlay-ek, akciók.</summary>
    internal static bool UseKagylo(ConfigurationData data)
    {
        bool changed = false;
        foreach (var movement in data.MovementAnimations)
        {
            if (MovementPaths.TryGetValue(movement.MovementState, out var path) && FindByPath(data, path) is { } source &&
                movement.AnimationSourceId != source.Id)
            {
                movement.AnimationSourceId = source.Id;
                changed = true;
            }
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
