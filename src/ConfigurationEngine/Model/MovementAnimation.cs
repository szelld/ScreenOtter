namespace ConfigurationEngine.Model;

using MonkeyStack.Core.Character;

/// <summary>
/// Egy karakter egy mozgásállapotához rendelt animáció. Karakterenként és mozgásállapotonként pontosan egy létezik;
/// ha hiányzik, a beépített alapértelmezett animáció érvényes.
/// </summary>
public class MovementAnimation
{
    /// <summary>A karakter (<see cref="Character"/>) azonosítója, a kulcs része; alapértelmezetten Mangó (1).</summary>
    public int CharacterId { get; set; } = ConfigurationDefaults.MangoCharacterId;

    /// <summary>A mozgásállapot, a kulcs része.</summary>
    public MovementState MovementState { get; set; }

    /// <summary>A hozzárendelt <see cref="AnimationSource"/> azonosítója.</summary>
    public int AnimationSourceId { get; set; }

    /// <summary>Lejátszási sebesség, képkocka / másodperc (<see cref="MonkeyStack.Core.Animation.IAnimation.FramesPerSecond"/>).</summary>
    public double FramesPerSecond { get; set; } = 10.0;
}
