namespace ConfigurationEngine.Model;

using System.IO;
using ConfigurationEngine.Media;
using MonkeyStack.Core.Character;

/// <summary>
/// Egy karakter felvétele a mappájából, névkonvenció alapján (docs/configuration_engine/characters.md, "Karakter
/// mappából"): a mappában az <c>idle</c>, <c>walking</c>, <c>falling</c> és <c>dragging</c> almappa a négy
/// mozgásállapot; az <c>actions</c> alatti, ismert nevű almappák az akciók fázisai; az <c>overlays</c> alatti almappák
/// forrásként kerülnek be (a szabályok közösek, nem cserélődnek). A beolvasás a szerkesztett másolatot bővíti: a
/// Mentésig semmi nem tárolódik.
/// </summary>
public static class CharacterFolderImport
{
    /// <summary>A négy kötelező mozgásállapot almappája.</summary>
    public static readonly IReadOnlyDictionary<MovementState, string> MovementFolders = new Dictionary<MovementState, string>
    {
        [MovementState.Idle] = "idle",
        [MovementState.Walking] = "walking",
        [MovementState.Falling] = "falling",
        [MovementState.Dragging] = "dragging",
    };

    /// <summary>
    /// Az <c>actions</c> alatti mappanevek (a Kagylónál használt nevek) és a fázisuk. Ezek mellett az általános
    /// <c>actions/&lt;fajta&gt;/&lt;fázis&gt;</c> alak is elfogadott (pl. <c>actions/pool/start</c>, kisbetűvel).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, (CharacterActionKind Kind, CharacterActionPhase Phase)> ActionFolders =
        new Dictionary<string, (CharacterActionKind, CharacterActionPhase)>(StringComparer.OrdinalIgnoreCase)
        {
            ["elejt"] = (CharacterActionKind.PropDrop, CharacterActionPhase.Drop),
            ["megremul"] = (CharacterActionKind.PropDrop, CharacterActionPhase.Startle),
            ["rohan"] = (CharacterActionKind.PropDrop, CharacterActionPhase.Run),
            ["szomoru"] = (CharacterActionKind.PropDrop, CharacterActionPhase.Sad),
            ["felvesz"] = (CharacterActionKind.PropDrop, CharacterActionPhase.PickUp),
            ["kagylo_foldon"] = (CharacterActionKind.PropDrop, CharacterActionPhase.Prop),
            ["kellek_foldon"] = (CharacterActionKind.PropDrop, CharacterActionPhase.Prop),
            ["ures_idle"] = (CharacterActionKind.PropDrop, CharacterActionPhase.EmptyIdle),
            ["ures_walking"] = (CharacterActionKind.PropDrop, CharacterActionPhase.EmptyWalking),
            ["ures_falling"] = (CharacterActionKind.PropDrop, CharacterActionPhase.EmptyFalling),
            ["ures_dragging"] = (CharacterActionKind.PropDrop, CharacterActionPhase.EmptyDragging),
            ["medence_elo"] = (CharacterActionKind.Pool, CharacterActionPhase.Start),
            ["medence_uszik"] = (CharacterActionKind.Pool, CharacterActionPhase.Loop),
            ["medence_el"] = (CharacterActionKind.Pool, CharacterActionPhase.End),
            ["napozas_elo"] = (CharacterActionKind.Sunbathe, CharacterActionPhase.Start),
            ["napozas"] = (CharacterActionKind.Sunbathe, CharacterActionPhase.Loop),
            ["napozas_el"] = (CharacterActionKind.Sunbathe, CharacterActionPhase.End),
            ["fuggoagy_elo"] = (CharacterActionKind.Hammock, CharacterActionPhase.Start),
            ["fuggoagy"] = (CharacterActionKind.Hammock, CharacterActionPhase.Loop),
            ["fuggoagy_el"] = (CharacterActionKind.Hammock, CharacterActionPhase.End),
            ["palma_bal"] = (CharacterActionKind.Hammock, CharacterActionPhase.LeftProp),
            ["palma_jobb"] = (CharacterActionKind.Hammock, CharacterActionPhase.RightProp),
            ["ugras_elo"] = (CharacterActionKind.Jump, CharacterActionPhase.Start),
            ["ugras"] = (CharacterActionKind.Jump, CharacterActionPhase.Loop),
            ["ugras_le"] = (CharacterActionKind.Jump, CharacterActionPhase.End),
        };

    /// <summary>
    /// Beolvassa a <paramref name="folder"/> karaktermappát a <paramref name="data"/> szerkesztett másolatba: új karakter
    /// (negatív ideiglenes azonosítóval), a négy mozgásállapot, a teljes akciók (kikapcsolva, a szállított alapértékekkel)
    /// és az overlay-források. A meglévő, azonos útvonalú forrásokat újrahasznosítja.
    /// </summary>
    /// <param name="assetsDirectory">Az alkalmazás <c>assets</c> mappája: az alatta lévő képek relatív útvonalat kapnak.</param>
    /// <returns>Az eredmény; hibánál (pl. hiányzó mozgásállapot) a <paramref name="data"/> változatlan.</returns>
    public static CharacterImportResult Import(ConfigurationData data, string folder, string assetsDirectory)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
        {
            return CharacterImportResult.Failed("A mappa nem található.");
        }

        var missing = MovementFolders.Where(m => !HasImages(Path.Combine(folder, m.Value))).Select(m => m.Value).ToList();
        if (missing.Count > 0)
        {
            return CharacterImportResult.Failed(
                $"A karakter mappájából hiányzik (vagy üres): {string.Join(", ", missing)}. Mind a négy mozgásállapot mappája kell.");
        }

        var warnings = new List<string>();
        string folderName = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));
        var character = new Character
        {
            Id = NextTemporaryId(data.Characters.Select(c => c.Id)),
            Name = UniqueName(Capitalize(folderName), data.Characters.Select(c => c.Name)),
            Folder = PortablePaths.ToStored(folder, assetsDirectory),
        };
        data.Characters.Add(character);
        int newSources = 0;

        int SourceFor(string subfolder, string label)
        {
            string stored = PortablePaths.ToStored(Path.Combine(folder, subfolder), assetsDirectory);
            if (data.AnimationSources.FirstOrDefault(s => SamePath(s.Path, stored)) is { } existing)
            {
                return existing.Id;
            }

            var source = new AnimationSource
            {
                Id = NextTemporaryId(data.AnimationSources.Select(s => s.Id)),
                Name = UniqueName($"{character.Name} – {label}", data.AnimationSources.Select(s => s.Name)),
                SourceType = AnimationSourceType.ImageFolder,
                Path = stored,
            };
            data.AnimationSources.Add(source);
            newSources++;
            return source.Id;
        }

        foreach (var (state, sub) in MovementFolders)
        {
            data.MovementAnimations.Add(ConfigurationDefaults.CreateMovementAnimation(state, SourceFor(sub, state.ToString()), character.Id));
        }

        // Akciók: a megtalált fázisok fajtánként; csak a teljes fajták lesznek akciók.
        var phases = new Dictionary<CharacterActionKind, Dictionary<CharacterActionPhase, string>>();
        string actionsFolder = Path.Combine(folder, "actions");
        if (Directory.Exists(actionsFolder))
        {
            foreach (var dir in Directory.EnumerateDirectories(actionsFolder))
            {
                string name = Path.GetFileName(dir);
                if (ActionFolders.TryGetValue(name, out var known) && HasImages(dir))
                {
                    Add(phases, known.Kind, known.Phase, Path.Combine("actions", name));
                    continue;
                }

                // actions/<fajta>/<fázis>
                if (Enum.TryParse<CharacterActionKind>(name, ignoreCase: true, out var kind) && Enum.IsDefined(kind))
                {
                    foreach (var phaseDir in Directory.EnumerateDirectories(dir))
                    {
                        if (Enum.TryParse<CharacterActionPhase>(Path.GetFileName(phaseDir), ignoreCase: true, out var phase) &&
                            Enum.IsDefined(phase) && HasImages(phaseDir))
                        {
                            Add(phases, kind, phase, Path.Combine("actions", name, Path.GetFileName(phaseDir)));
                        }
                    }

                    continue;
                }

                warnings.Add($"Ismeretlen akciómappa, kimaradt: actions/{name}");
            }
        }

        int newActions = 0;
        foreach (var (kind, found) in phases)
        {
            var required = CharacterActionPhases.For(kind);
            var absent = required.Where(p => !found.ContainsKey(p)).ToList();
            if (absent.Count > 0)
            {
                warnings.Add($"{kind}: hiányzó fázis(ok): {string.Join(", ", absent)}; ez az akció kimaradt.");
                continue;
            }

            var template = KagyloDefaults.CreateActionRows().FirstOrDefault(a => a.Kind == kind) ?? new CharacterAction { Kind = kind };
            var action = new CharacterAction
            {
                Id = NextTemporaryId(data.CharacterActions.Select(a => a.Id)),
                Name = UniqueName($"{character.Name} – {template.Name}", data.CharacterActions.Select(a => a.Name)),
                CharacterId = character.Id,
                IsEnabled = false,
                Kind = kind,
                ChancePercent = template.ChancePercent,
                CooldownSeconds = template.CooldownSeconds,
                MinDurationSeconds = Math.Max(1, template.MinDurationSeconds),
                MaxDurationSeconds = Math.Max(1, template.MaxDurationSeconds),
                InactivityMinutes = template.InactivityMinutes,
                FramesPerSecond = template.FramesPerSecond,
            };
            foreach (var phase in required)
            {
                action.Animations.Add(new CharacterActionAnimation
                {
                    CharacterActionId = action.Id,
                    Phase = phase,
                    AnimationSourceId = SourceFor(found[phase], found[phase].Replace('\\', '/')),
                });
            }

            data.CharacterActions.Add(action);
            newActions++;
        }

        // Overlay-ek: csak forrásként (a szabályok közösek).
        int overlays = 0;
        string overlaysFolder = Path.Combine(folder, "overlays");
        if (Directory.Exists(overlaysFolder))
        {
            foreach (var dir in Directory.EnumerateDirectories(overlaysFolder).Where(HasImages))
            {
                SourceFor(Path.Combine("overlays", Path.GetFileName(dir)), $"overlay {Path.GetFileName(dir)}");
                overlays++;
            }
        }

        return new CharacterImportResult(character, newSources, newActions, overlays, warnings, null);
    }

    private static void Add(
        Dictionary<CharacterActionKind, Dictionary<CharacterActionPhase, string>> phases,
        CharacterActionKind kind,
        CharacterActionPhase phase,
        string subfolder)
    {
        if (!phases.TryGetValue(kind, out var map))
        {
            phases[kind] = map = [];
        }

        map.TryAdd(phase, subfolder);
    }

    private static bool HasImages(string folder) =>
        Directory.Exists(folder) &&
        Directory.EnumerateFiles(folder).Any(f => ConfigurationLimits.ImageExtensions.Contains(Path.GetExtension(f)));

    private static bool SamePath(string a, string b) =>
        string.Equals(a.Replace('\\', '/').TrimEnd('/'), b.Replace('\\', '/').TrimEnd('/'), StringComparison.OrdinalIgnoreCase);

    private static int NextTemporaryId(IEnumerable<int> ids) => Math.Min(0, ids.DefaultIfEmpty(0).Min()) - 1;

    private static string Capitalize(string name) =>
        string.IsNullOrEmpty(name) ? "Karakter" : char.ToUpperInvariant(name[0]) + name[1..];

    private static string UniqueName(string name, IEnumerable<string> taken)
    {
        var set = new HashSet<string>(taken, StringComparer.InvariantCultureIgnoreCase);
        if (name.Length > ConfigurationLimits.NameMaxLength)
        {
            name = name[..ConfigurationLimits.NameMaxLength];
        }

        if (!set.Contains(name))
        {
            return name;
        }

        for (int i = 2; ; i++)
        {
            string suffix = $" ({i})";
            string candidate = (name.Length + suffix.Length > ConfigurationLimits.NameMaxLength
                ? name[..(ConfigurationLimits.NameMaxLength - suffix.Length)]
                : name) + suffix;
            if (!set.Contains(candidate))
            {
                return candidate;
            }
        }
    }
}

/// <summary>Egy karaktermappa beolvasásának eredménye (<see cref="CharacterFolderImport.Import"/>).</summary>
/// <param name="Character">Az új karakter; <c>null</c>, ha a beolvasás nem sikerült.</param>
/// <param name="NewSources">Ennyi új forrás jött létre (a meglévő, azonos útvonalúak újrahasznosultak).</param>
/// <param name="Actions">Ennyi akció jött létre (kikapcsolva).</param>
/// <param name="Overlays">Ennyi overlay-mappát talált.</param>
/// <param name="Warnings">Ami kimaradt, és miért.</param>
/// <param name="Error">A hiba, ha a beolvasás nem sikerült.</param>
public sealed record CharacterImportResult(
    Character? Character, int NewSources, int Actions, int Overlays, IReadOnlyList<string> Warnings, string? Error)
{
    public static CharacterImportResult Failed(string error) => new(null, 0, 0, 0, [], error);

    /// <summary>Egy sorban, a felhasználónak.</summary>
    public string Summary => Error ?? (Character is null ? string.Empty
        : $"„{Character.Name}” felvéve: 4 mozgásállapot, {Actions} akció (kikapcsolva), {Overlays} overlay, {NewSources} új forrás."
          + (Warnings.Count > 0 ? " " + string.Join(" ", Warnings) : string.Empty));
}
