namespace CharacterEngine.Tests;

using System.IO;
using CharacterEngine;
using ConfigurationEngine;
using ConfigurationEngine.Media;
using ConfigurationEngine.Model;
using ConfigurationEngine.Storage;
using ConfigurationEngine.Validation;
using Microsoft.Data.Sqlite;
using MonkeyStack.Core.Character;
using MonkeyStack.Core.Timing;

/// <summary>A vidrás alkalmazás saját adatbázisának beállítása induláskor (<see cref="KagyloProfile"/>, docs/single_exe.md).</summary>
public sealed class KagyloProfileTests : IDisposable
{
    private static readonly string Assets = Path.Combine(AppContext.BaseDirectory, "assets");
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "MonkeyStackTests", Guid.NewGuid().ToString("N"));
    private readonly FrameLoop _loop = new();
    private readonly ConfigurationService _editor;

    public KagyloProfileTests()
    {
        var media = new MediaValidator();
        var store = new SqliteConfigurationStore(Path.Combine(_directory, "config.db"), mediaValidator: media);
        _editor = new ConfigurationService(store, new FrameLoader(), media, _loop);
        _editor.InitializeAsync().GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        _editor.Dispose();
        _loop.Dispose();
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

    private async Task<ConfigurationData> Stored() => (await _editor.LoadAsync()).Data;

    private static string PathOf(ConfigurationData data, int sourceId) => data.AnimationSources.Single(s => s.Id == sourceId).Path;

    [Fact]
    public async Task NewDatabase_StartsAsTheOtter_WithOtterOverlaysAndAllActionsOn()
    {
        Assert.True(await KagyloProfile.ApplyAsync(_editor, newDatabase: true, Assets));

        var data = await Stored();
        Assert.Equal(KagyloDefaults.KagyloCharacterId, data.Character.ActiveCharacterId);
        Assert.Equal(
            ["characters/kagylo/idle", "characters/kagylo/walking", "characters/kagylo/falling", "characters/kagylo/dragging"],
            data.MovementAnimations.Where(m => m.CharacterId == data.Character.ActiveCharacterId)
                .OrderBy(m => m.MovementState).Select(m => PathOf(data, m.AnimationSourceId)));
        Assert.Equal("characters/kagylo/overlays/goz", PathOf(data, data.BehaviorRules.Single(r => r.Name == "Kis tűz").AnimationSourceId));
        Assert.Equal("characters/kagylo/overlays/tengericsillag", PathOf(data, data.BehaviorRules.Single(r => r.Name == "Unatkozás").AnimationSourceId));
        Assert.Equal("characters/mango/overlays/nagy_tuz", PathOf(data, data.BehaviorRules.Single(r => r.Name == "Nagy tűz").AnimationSourceId)); // nincs vidrás megfelelője
        Assert.All(data.CharacterActions, a => Assert.True(a.IsEnabled));
    }

    [Fact]
    public async Task ExistingDatabase_KeepsTheChosenCharacter()
    {
        Assert.False(await KagyloProfile.ApplyAsync(_editor, newDatabase: false, Assets));

        var data = await Stored();
        Assert.Equal(ConfigurationDefaults.MangoCharacterId, data.Character.ActiveCharacterId);
    }

    [Fact]
    public void AbsolutePathIntoARepoAssetsFolder_BecomesRelative_WhenTheAppHasThatImage()
    {
        var data = ShippedData();
        data.AnimationSources.Single(s => s.Id == 1).Path = @"C:\Valahol\Repo\assets\characters\kagylo\idle";
        data.AnimationSources.Single(s => s.Id == 2).Path = @"D:\Sajat\kepek\walking";
        data.AnimationSources.Single(s => s.Id == 3).Path = @"C:\Valahol\Repo\assets\nincs_ilyen";
        Assert.True(KagyloProfile.MakePathsPortable(data, Assets));

        Assert.Equal("characters/kagylo/idle", PathOf(data, 1));
        Assert.Equal(@"D:\Sajat\kepek\walking", PathOf(data, 2)); // nem assets mappa: marad
        Assert.Equal(@"C:\Valahol\Repo\assets\nincs_ilyen", PathOf(data, 3)); // az alkalmazásban nincs ilyen kép: marad
    }
}
