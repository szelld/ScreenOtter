namespace MonkeyStack.Core.Character;

/// <summary>
/// A Karakter szerepinterfésze teszteléshez (Extension Interface minta): egy unatkozós jelenet azonnali kérése, pl. az
/// OS Mock View gombjairól. Leírás: docs/character_engine/boredom_test_buttons.md és docs/character_engine/jump.md.
/// </summary>
public interface ICharacterActionTrigger
{
    /// <summary>
    /// Kéri a megadott unatkozós jelenetet (<see cref="CharacterActionPhases.IsBoredom"/>). A kérés a szünetet, a súlyt és
    /// az inaktivitási küszöböt figyelmen kívül hagyja, és a futó akciót megszakítja; akkor indul, amikor a karakter a
    /// talajon van, a jelenet elfér, és a felhasználó (akár szimuláltan) legalább egy perce inaktív. Ha ez rövid időn
    /// belül nem teljesül, a kérés elévül; egy újabb kérés felülírja az előzőt. Bármelyik szálról hívható.
    /// </summary>
    /// <returns>Hamis, ha nincs ilyen fajtájú bekapcsolt, betölthető unatkozós akció (a kérés ekkor elvész).</returns>
    bool RequestBoredomScene(CharacterActionKind kind);

    /// <summary>
    /// Kér egy ugrást (<see cref="CharacterActionKind.Jump"/>) egy elérhető másik ablakra vagy a tálcára. A kérés az esélyt
    /// és a szünetet figyelmen kívül hagyja, a futó akciót megszakítja; akkor indul, amikor a karakter a talajon van. Ha nincs
    /// elérhető másik felület, a saját felületén szökken előre. Ha rövid időn belül nem indulhat (pl. végig a levegőben van),
    /// elévül; egy újabb kérés felülírja az előzőt. Bármelyik szálról hívható.
    /// </summary>
    /// <returns>Hamis, ha nincs bekapcsolt, betölthető ugrás akció (a kérés ekkor elvész).</returns>
    bool RequestJump();

    /// <summary>A legutóbbi kérés (fajtája és állapota), vagy <c>null</c>, ha még nem volt. Bármelyik szálról olvasható.</summary>
    ActionRequestStatus? LastRequest { get; }
}

/// <summary>Egy kért jelenet vagy ugrás állapota (<see cref="ICharacterActionTrigger.LastRequest"/>).</summary>
public enum ActionRequestState
{
    /// <summary>Elfogadva, indulásra vár (pl. amíg a karakter a levegőben van).</summary>
    Pending,

    /// <summary>Elindult.</summary>
    Started,

    /// <summary>Nem indulhatott el a várakozási időn belül (pl. nem fért el, vagy végig a levegőben volt), ezért elévült.</summary>
    Expired
}

/// <param name="Kind">A kért akció fajtája.</param>
/// <param name="State">Hol tart a kérés.</param>
/// <param name="Sequence">A kérés sorszáma: egy újabb kérés nagyobb, így a megjelenítő észreveszi az újat.</param>
public sealed record ActionRequestStatus(CharacterActionKind Kind, ActionRequestState State, long Sequence);
