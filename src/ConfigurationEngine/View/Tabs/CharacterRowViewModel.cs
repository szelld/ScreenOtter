namespace ConfigurationEngine.View.Tabs;

using ConfigurationEngine.Model;
using ConfigurationEngine.Validation;

/// <summary>
/// Egy karakter a „Karakter” fül karakterlistájában (docs/configuration_engine/characters.md, "Konfigurációs ablak"): a
/// neve szerkeszthető, és jelzi, ha ő az aktív.
/// </summary>
public sealed class CharacterRowViewModel : EditableItemViewModel
{
    private readonly int _index;

    public CharacterRowViewModel(ConfigurationWindowViewModel owner, Character character, int index)
        : base(owner)
    {
        Character = character ?? throw new ArgumentNullException(nameof(character));
        _index = index;
        Name = Field(nameof(Model.Character.Name), () => Character.Name, text =>
        {
            Character.Name = text;
            OnPropertyChanged(nameof(Label));
            return null;
        });
    }

    public Character Character { get; }

    public override ConfigurationItemKind Kind => ConfigurationItemKind.Character;

    public override string ItemKey => ItemKeys.For(Character, _index);

    /// <summary>A név (kötelező, egyedi).</summary>
    public InputField Name { get; }

    /// <summary>Ez az aktív karakter: az ő mozgása és akciói futnak.</summary>
    public bool IsActive => Owner.Data?.Character.ActiveCharacterId == Character.Id;

    /// <summary>A lista felirata, pl. <c>Kagyló (aktív)</c>.</summary>
    public string Label => IsActive ? $"{Character.Name} (aktív)" : Character.Name;

    /// <summary>A mappa, ahonnan felvettük, vagy <c>–</c>.</summary>
    public string FolderText => string.IsNullOrWhiteSpace(Character.Folder) ? "–" : Character.Folder;

    /// <summary>A feliratok frissítése (pl. aktívvá tétel után).</summary>
    public void RefreshLabels()
    {
        OnPropertyChanged(nameof(IsActive));
        OnPropertyChanged(nameof(Label));
    }
}
