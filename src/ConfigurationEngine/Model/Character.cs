namespace ConfigurationEngine.Model;

/// <summary>
/// Egy karakter (pl. Mangó, Kagyló): a saját mozgási animációi (<see cref="MovementAnimation.CharacterId"/>) és akciói
/// (<see cref="CharacterAction.CharacterId"/>) tartoznak hozzá. Egyszerre egy aktív
/// (<see cref="CharacterSettings.ActiveCharacterId"/>); a szabályok overlay-ei közösek. Leírás:
/// docs/configuration_engine/characters.md.
/// </summary>
public class Character
{
    /// <summary>Elsődleges kulcs; új, még nem mentett karakternél egyedi negatív ideiglenes azonosító.</summary>
    public int Id { get; set; }

    /// <summary>Megjelenített név (1–64 karakter, egyedi).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// A karakter mappája (az <c>assets</c> mappához képest vagy teljes útvonal), ahonnan a képeit felvettük; csak
    /// tájékoztató (az újbóli beolvasáshoz). <c>null</c>, ha a karakter nem mappából készült.
    /// </summary>
    public string? Folder { get; set; }
}
