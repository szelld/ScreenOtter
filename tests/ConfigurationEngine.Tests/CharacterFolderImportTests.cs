namespace ConfigurationEngine.Tests;

using System.IO;
using ConfigurationEngine.Model;
using ConfigurationEngine.Storage;
using ConfigurationEngine.Validation;
using Microsoft.Data.Sqlite;
using MonkeyStack.Core.Character;

/// <summary>
/// Karakter felvétele a mappájából névkonvenció alapján (docs/configuration_engine/characters.md, "Karakter mappából"),
/// és a karakterek mentése.
/// </summary>
public sealed class CharacterFolderImportTests : IDisposable
{
    private static readonly string Assets = Path.Combine(AppContext.BaseDirectory, "assets");
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "MonkeyStackTests", Guid.NewGuid().ToString("N"));
    private readonly ConfigurationValidator _validator = new();

    public CharacterFolderImportTests() => Directory.CreateDirectory(_directory);

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try
        {
            Directory.Delete(_directory, recursive: true);
        }
        catch (DirectoryNotFoundException)
        {
        }
    }

    private static ConfigurationData ShippedData() => new()
    {
        AnimationSources =
        [
            .. ConfigurationDefaults.CreateMovementSources(),
            .. ConfigurationDefaults.CreateOverlaySources(),
            .. KagyloDefaults.CreateSources()
        ],
        Characters = [.. ConfigurationDefaults.CreateCharacters(), .. KagyloDefaults.CreateCharacters()],
        MovementAnimations = [.. ConfigurationDefaults.CreateMovementAnimations(), .. KagyloDefaults.CreateMovementAnimations()],
        BehaviorRules = ConfigurationDefaults.CreateDefaultRules(),
        Character = ConfigurationDefaults.CreateCharacterSettings(),
        MetricPollings = ConfigurationDefaults.CreateMetricPollings(),
        CharacterActions = KagyloDefaults.CreateActions()
    };

    /// <summary>Egy karaktermappa a teszt saját (az assets mappán kívüli) könyvtárában, a megadott almappákkal.</summary>
    private string MakeCharacterFolder(string name, params string[] subfolders)
    {
        string image = Path.Combine(Assets, "characters", "mango", "idle", "frame1.png");
        string root = Path.Combine(_directory, name);
        foreach (var sub in subfolders)
        {
            string dir = Path.Combine(root, sub);
            Directory.CreateDirectory(dir);
            File.Copy(image, Path.Combine(dir, "frame1.png"));
        }

        return root;
    }

    [Fact]
    public void ShippedOtterFolder_FindsEverythingByName_AndReusesTheShippedSources()
    {
        var data = ShippedData();
        int sourcesBefore = data.AnimationSources.Count;

        var result = CharacterFolderImport.Import(data, Path.Combine(Assets, "characters", "kagylo"), Assets);

        Assert.Null(result.Error);
        var character = result.Character!;
        Assert.Equal("Kagylo", character.Name);
        Assert.Equal("characters/kagylo", character.Folder);
        Assert.True(character.Id < 0);

        // A szállított forrásokat (azonos relatív útvonal) újrahasznosította.
        Assert.Equal(0, result.NewSources);
        Assert.Equal(sourcesBefore, data.AnimationSources.Count);
        Assert.Equal(
            [105, 106, 107, 108],
            data.MovementAnimations.Where(m => m.CharacterId == character.Id).OrderBy(m => m.MovementState).Select(m => m.AnimationSourceId));

        // Mind az öt akciófajta teljes: kikapcsolva, a karakteréi, a szállított alapértékekkel.
        var actions = data.CharacterActions.Where(a => a.CharacterId == character.Id).ToList();
        Assert.Equal(
            Enum.GetValues<CharacterActionKind>().Order(),
            actions.Select(a => a.Kind).Order());
        Assert.All(actions, a => Assert.False(a.IsEnabled));
        Assert.Equal(25, actions.Single(a => a.Kind == CharacterActionKind.Jump).ChancePercent);
        Assert.Equal(5, result.Overlays);
        Assert.Empty(result.Warnings);

        Assert.True(_validator.Validate(data).IsValid, string.Join(Environment.NewLine, _validator.Validate(data).Errors));
    }

    [Fact]
    public void FolderOutsideTheAssets_GetsNewSourcesWithFullPaths_AndTheGenericActionLayout()
    {
        var data = ShippedData();
        string folder = MakeCharacterFolder(
            "pingvin",
            "idle", "walking", "falling", "dragging",
            "actions/pool/start", "actions/pool/loop", "actions/pool/end",
            "actions/jump/start", // hiányos: kimarad
            "actions/ismeretlen",
            "overlays/sapka");

        var result = CharacterFolderImport.Import(data, folder, Assets);

        var character = result.Character!;
        Assert.Equal("Pingvin", character.Name);
        Assert.Equal(folder, character.Folder);
        Assert.Equal(4 + 3 + 1, result.NewSources);
        Assert.Equal(Path.Combine(folder, "idle"), data.AnimationSources.Single(s => s.Name == "Pingvin – Idle").Path);
        var pool = Assert.Single(data.CharacterActions, a => a.CharacterId == character.Id);
        Assert.Equal(CharacterActionKind.Pool, pool.Kind);
        Assert.Equal(3, pool.Animations.Count);
        Assert.Contains(result.Warnings, w => w.Contains("Jump"));
        Assert.Contains(result.Warnings, w => w.Contains("actions/ismeretlen"));
        Assert.Contains("„Pingvin” felvéve", result.Summary);
        Assert.True(_validator.Validate(data).IsValid, string.Join(Environment.NewLine, _validator.Validate(data).Errors));
    }

    [Fact]
    public void MissingMovementFolder_IsAnError_AndChangesNothing()
    {
        var data = ShippedData();
        int characters = data.Characters.Count;
        string folder = MakeCharacterFolder("hianyos", "idle", "falling", "dragging");

        var result = CharacterFolderImport.Import(data, folder, Assets);

        Assert.Null(result.Character);
        Assert.Contains("walking", result.Error);
        Assert.Equal(characters, data.Characters.Count);
    }

    [Fact]
    public void SameFolderTwice_GetsAUniqueName()
    {
        var data = ShippedData();
        string folder = MakeCharacterFolder("roka", "idle", "walking", "falling", "dragging");

        CharacterFolderImport.Import(data, folder, Assets);
        var second = CharacterFolderImport.Import(data, folder, Assets);

        Assert.Equal("Roka (2)", second.Character!.Name);
        Assert.Equal(0, second.NewSources);
    }

    [Fact]
    public async Task NewCharacter_IsSavedWithRealIds_AndCanBeMadeActive()
    {
        var store = new SqliteConfigurationStore(Path.Combine(_directory, "config.db"));
        var data = (await store.LoadAsync()).Data;
        string folder = MakeCharacterFolder("pingvin", "idle", "walking", "falling", "dragging", "actions/pool/start", "actions/pool/loop", "actions/pool/end");
        var character = CharacterFolderImport.Import(data, folder, Assets).Character!;
        data.Character.ActiveCharacterId = character.Id;

        await store.SaveAsync(data);
        var reloaded = (await store.LoadAsync()).Data;

        var saved = reloaded.Characters.Single(c => c.Name == "Pingvin");
        Assert.True(saved.Id > 3);
        Assert.Equal(saved.Id, character.Id); // a hívó objektuma is a valódi azonosítót kapta
        Assert.Equal(saved.Id, reloaded.Character.ActiveCharacterId);
        Assert.Equal(4, reloaded.MovementAnimations.Count(m => m.CharacterId == saved.Id));
        Assert.Equal(saved.Id, reloaded.CharacterActions.Single(a => a.Kind == CharacterActionKind.Pool && a.CharacterId != KagyloDefaults.KagyloCharacterId).CharacterId);
    }

    [Fact]
    public async Task DeletedCharacter_TakesItsMovementsAndActionsWithIt()
    {
        var store = new SqliteConfigurationStore(Path.Combine(_directory, "config.db"));
        var data = (await store.LoadAsync()).Data;
        data.Characters.RemoveAll(c => c.Id == KagyloDefaults.KagyloV1CharacterId);
        data.MovementAnimations.RemoveAll(m => m.CharacterId == KagyloDefaults.KagyloV1CharacterId);

        await store.SaveAsync(data);
        var reloaded = (await store.LoadAsync()).Data;

        Assert.Equal([1, 2], reloaded.Characters.Select(c => c.Id));
        Assert.DoesNotContain(reloaded.MovementAnimations, m => m.CharacterId == KagyloDefaults.KagyloV1CharacterId);
    }

    [Fact]
    public void ActiveCharacterThatDoesNotExist_IsAnError()
    {
        var data = ShippedData();
        data.Character.ActiveCharacterId = 99;

        Assert.Contains(_validator.Validate(data).Errors, e => e.PropertyName == nameof(CharacterSettings.ActiveCharacterId));
    }

    [Fact]
    public void DuplicateCharacterName_IsAnError()
    {
        var data = ShippedData();
        data.Characters[2].Name = "kagyló";

        Assert.Contains(_validator.Validate(data).Errors, e => e.Kind == ConfigurationItemKind.Character && e.PropertyName == nameof(Character.Name));
    }
}
