namespace ConfigurationEngine.View.Tabs;

using System.Collections.ObjectModel;
using ConfigurationEngine.Media;
using ConfigurationEngine.Model;
using MonkeyStack.Core.Character;

/// <summary>
/// A „Karakter” fül (view.md, "1. Karakter mérete" és "2. Mozgási animációk"; karakterek:
/// docs/configuration_engine/characters.md, "Konfigurációs ablak"): felül a karakterek listája (felvétel mappából, új,
/// törlés, aktívvá tétel, átnevezés), alatta a méret, majd a kiválasztott karakter négy mozgásállapota. Minden
/// változás a szerkesztett másolatban történik, és Mentéskor tárolódik.
/// </summary>
public sealed class CharacterTabViewModel : TabViewModel
{
    private readonly IMediaBrowser? _browser;
    private readonly string _assetsDirectory;
    private CharacterSizeViewModel? _size;
    private CharacterRowViewModel? _selectedCharacter;
    private string _message = string.Empty;

    /// <param name="browser">A mappaválasztó a „Karakter mappából…” gombhoz; nélküle a gomb nem használható.</param>
    /// <param name="assetsDirectory">Az alkalmazás <c>assets</c> mappája (az alatta lévő képek relatív útvonalat kapnak).</param>
    public CharacterTabViewModel(ConfigurationWindowViewModel owner, IMediaBrowser? browser = null, string? assetsDirectory = null)
        : base(owner)
    {
        _browser = browser;
        _assetsDirectory = assetsDirectory ?? new MediaPathResolver().AssetsDirectory;
        ImportFolderCommand = new RelayCommand(ImportFolder, () => _browser is not null && Owner.Data is not null);
        NewCharacterCommand = new RelayCommand(NewCharacter, () => SelectedCharacter is not null);
        DeleteCharacterCommand = new RelayCommand(DeleteCharacter, () => SelectedCharacter is { IsActive: false } && Characters.Count > 1);
        ActivateCommand = new RelayCommand(Activate, () => SelectedCharacter is { IsActive: false });
    }

    public override int TabIndex => ConfigurationWindowViewModel.CharacterTabIndex;

    /// <summary>A karakter mérete; <c>null</c>, amíg nincs betöltött másolat.</summary>
    public CharacterSizeViewModel? Size
    {
        get => _size;
        private set => SetProperty(ref _size, value);
    }

    /// <summary>A karakterek, az azonosítójuk sorrendjében.</summary>
    public ObservableCollection<CharacterRowViewModel> Characters { get; } = [];

    /// <summary>A kiválasztott karakter: az ő mozgási animációi látszanak alatta.</summary>
    public CharacterRowViewModel? SelectedCharacter
    {
        get => _selectedCharacter;
        set
        {
            if (SetProperty(ref _selectedCharacter, value))
            {
                RebuildMovementRows();
                OnPropertyChanged(nameof(MovementTitle));
                RefreshCommands();
            }
        }
    }

    /// <summary>A mozgási animációk címe, pl. <c>Mozgási animációk – Kagyló</c>.</summary>
    public string MovementTitle => SelectedCharacter is { } c ? $"Mozgási animációk – {c.Character.Name}" : "Mozgási animációk";

    /// <summary>A kiválasztott karakter mozgási animációinak sorai: Idle, Walking, Falling, Dragging.</summary>
    public ObservableCollection<MovementRowViewModel> MovementRows { get; } = [];

    /// <summary>A forrásválasztó lista elemei (a szerkesztett másolat forrásai).</summary>
    public ObservableCollection<SourceOption> SourceOptions => Owner.SourceOptions;

    /// <summary>„Karakter mappából…”: a kiválasztott karaktermappa beolvasása névkonvenció alapján.</summary>
    public RelayCommand ImportFolderCommand { get; }

    /// <summary>„Új karakter”: a kiválasztott karakter mozgási animációinak másolatával.</summary>
    public RelayCommand NewCharacterCommand { get; }

    /// <summary>„Törlés”: a kiválasztott (nem aktív) karakter a mozgási animációival és akcióival.</summary>
    public RelayCommand DeleteCharacterCommand { get; }

    /// <summary>„Aktívvá tesz”: ezután a kiválasztott karakter mozgása és akciói futnak.</summary>
    public RelayCommand ActivateCommand { get; }

    /// <summary>Az utolsó művelet eredménye (pl. mi került be a mappából, és mi maradt ki).</summary>
    public string Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    protected override IEnumerable<EditableItemViewModel> Items =>
        (Size is null ? [] : new EditableItemViewModel[] { Size })
            .Concat(Characters)
            .Concat(MovementRows);

    protected override void Rebuild(DataReloadReason reason)
    {
        var selectedId = SelectedCharacter?.Character.Id;
        Characters.Clear();
        _selectedCharacter = null;

        // Az előnézeteket itt nem dobjuk el: mentés után az új sorok átveszik őket (PreviewManager.KeepDuring).
        MovementRows.Clear();
        var data = Owner.Data;
        if (data is null)
        {
            Size = null;
            MovementRows.Clear();
            RefreshCommands();
            return;
        }

        Size = new CharacterSizeViewModel(Owner, data.Character);
        for (var i = 0; i < data.Characters.Count; i++)
        {
            Characters.Add(new CharacterRowViewModel(Owner, data.Characters[i], i));
        }

        SelectedCharacter = Characters.FirstOrDefault(c => c.Character.Id == selectedId)
            ?? Characters.FirstOrDefault(c => c.IsActive)
            ?? Characters.FirstOrDefault();
        RefreshCommands();
    }

    protected override void RefreshPreviews()
    {
        foreach (var row in MovementRows)
        {
            row.RefreshPreview();
        }
    }

    protected override void Select(EditableItemViewModel item)
    {
        SelectedCharacter = item switch
        {
            CharacterRowViewModel character => character,
            MovementRowViewModel movement => Characters.FirstOrDefault(c => c.Character.Id == movement.Movement.CharacterId),
            _ => SelectedCharacter
        };
    }

    private void RebuildMovementRows()
    {
        // Másik karakter kiválasztásakor a régi sorok előnézetei eldobódnak (újraépítéskor a lista már üres).
        foreach (var row in MovementRows)
        {
            row.Preview.Release();
        }

        MovementRows.Clear();
        if (Owner.Data is not { } data || SelectedCharacter is not { } character)
        {
            return;
        }

        // A tároló minden karakter minden állapotához ad sort (a hiányzót a szállított alapanimációval), így mindig négy van.
        foreach (var state in Enum.GetValues<MovementState>())
        {
            if (data.MovementAnimations.FirstOrDefault(m => m.CharacterId == character.Character.Id && m.MovementState == state) is { } movement)
            {
                MovementRows.Add(new MovementRowViewModel(Owner, movement));
            }
        }

        RefreshPreviews();
    }

    private void ImportFolder()
    {
        if (_browser?.PickFolder() is not { } folder || Owner.Data is not { } data)
        {
            return;
        }

        var result = CharacterFolderImport.Import(data, folder, _assetsDirectory);
        Message = result.Summary;
        if (result.Character is { } character)
        {
            AfterStructureChange(character.Id);
        }
    }

    private void NewCharacter()
    {
        if (Owner.Data is not { } data || SelectedCharacter is not { } template)
        {
            return;
        }

        var character = new Character
        {
            Id = Math.Min(0, data.Characters.Select(c => c.Id).DefaultIfEmpty(0).Min()) - 1,
            Name = UniqueName("Új karakter", data),
        };
        data.Characters.Add(character);
        foreach (var movement in data.MovementAnimations.Where(m => m.CharacterId == template.Character.Id).ToList())
        {
            data.MovementAnimations.Add(new MovementAnimation
            {
                CharacterId = character.Id,
                MovementState = movement.MovementState,
                AnimationSourceId = movement.AnimationSourceId,
                FramesPerSecond = movement.FramesPerSecond,
            });
        }

        Message = $"„{character.Name}” létrehozva „{template.Character.Name}” mozgásával; a forrásokat alább cserélheted.";
        AfterStructureChange(character.Id);
    }

    private void DeleteCharacter()
    {
        if (Owner.Data is not { } data || SelectedCharacter is not { IsActive: false } row || data.Characters.Count <= 1)
        {
            return;
        }

        int id = row.Character.Id;
        int actions = data.CharacterActions.RemoveAll(a => a.CharacterId == id);
        data.MovementAnimations.RemoveAll(m => m.CharacterId == id);
        data.Characters.Remove(row.Character);
        Owner.ClearInputErrors(row.Kind, row.ItemKey);
        Message = actions == 0
            ? $"„{row.Character.Name}” törölve."
            : $"„{row.Character.Name}” törölve, a {actions} akciójával együtt. A forrásai megmaradtak (a Források fülön törölhetők).";
        AfterStructureChange(Owner.Data.Character.ActiveCharacterId);
    }

    private void Activate()
    {
        if (Owner.Data is not { } data || SelectedCharacter is not { } row)
        {
            return;
        }

        data.Character.ActiveCharacterId = row.Character.Id;
        foreach (var character in Characters)
        {
            character.RefreshLabels();
        }

        Message = $"„{row.Character.Name}” lesz az aktív karakter (Mentés után).";
        Owner.NotifyEdited();
        RefreshCommands();
    }

    /// <summary>A karakterlista megváltozott: újraépítés (az indexalapú kulcsok miatt), kijelölés, értesítés.</summary>
    private void AfterStructureChange(int selectId)
    {
        Owner.NotifyEdited();
        Rebuild(DataReloadReason.Opened);
        SelectedCharacter = Characters.FirstOrDefault(c => c.Character.Id == selectId) ?? SelectedCharacter;
        Owner.NotifyEdited();
    }

    private void RefreshCommands()
    {
        ImportFolderCommand.RaiseCanExecuteChanged();
        NewCharacterCommand.RaiseCanExecuteChanged();
        DeleteCharacterCommand.RaiseCanExecuteChanged();
        ActivateCommand.RaiseCanExecuteChanged();
    }

    private static string UniqueName(string name, ConfigurationData data)
    {
        var taken = data.Characters.Select(c => c.Name).ToHashSet(StringComparer.InvariantCultureIgnoreCase);
        if (!taken.Contains(name))
        {
            return name;
        }

        for (int i = 2; ; i++)
        {
            if (!taken.Contains($"{name} ({i})"))
            {
                return $"{name} ({i})";
            }
        }
    }
}
