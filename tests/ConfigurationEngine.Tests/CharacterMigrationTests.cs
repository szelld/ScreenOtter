namespace ConfigurationEngine.Tests;

using System.IO;
using ConfigurationEngine.Model;
using ConfigurationEngine.Storage;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MonkeyStack.Core.Character;

/// <summary>
/// A karakterek bevezetése egy meglévő (az ugrás akcióig migrált) adatbázison (docs/configuration_engine/characters.md,
/// "Migráció"): a felhasználó beállításai megmaradnak, az útvonalak a karakterenkénti mappákra mutatnak.
/// </summary>
public sealed class CharacterMigrationTests : IDisposable
{
    private const string LastMigrationBeforeCharacters = "20261203141409_AddJumpAction";

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "MonkeyStackTests", Guid.NewGuid().ToString("N"));
    private readonly string _databasePath;

    public CharacterMigrationTests()
    {
        Directory.CreateDirectory(_directory);
        _databasePath = Path.Combine(_directory, "config.db");
    }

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

    private void CreateOldDatabase(params string[] sql)
    {
        using (var context = ConfigurationDbContext.Create(_databasePath))
        {
            context.GetService<IMigrator>().Migrate(LastMigrationBeforeCharacters);
        }

        using var connection = new SqliteConnection(ConfigurationDbContext.ConnectionString(_databasePath));
        connection.Open();
        foreach (var statement in sql)
        {
            using var command = connection.CreateCommand();
            command.CommandText = statement;
            command.ExecuteNonQuery();
        }
    }

    [Fact]
    public async Task OldDatabase_KeepsTheUsersChoices_AndGetsTheThreeCharacters()
    {
        CreateOldDatabase(
            "INSERT INTO AnimationSource (Id, Name, SourceType, Path) VALUES (201, 'Repóból', 'ImageFolder', 'C:\\Repo\\assets\\movement\\idle')",
            "UPDATE MovementAnimation SET AnimationSourceId = 201 WHERE MovementState = 'Idle'",
            "UPDATE MovementAnimation SET AnimationSourceId = 106, FramesPerSecond = 12 WHERE MovementState = 'Walking'",
            "UPDATE CharacterAction SET IsEnabled = 1, ChancePercent = 99 WHERE Id = 1",
            "INSERT INTO AnimationSource (Id, Name, SourceType, Path) VALUES (200, 'Saját', 'ImageFolder', 'overlays\\sajat')");

        var result = await new SqliteConfigurationStore(_databasePath).LoadAsync();
        var data = result.Data;

        // Karakterek: Mangó (aktív), Kagyló, Kagyló v1, mind a négy mozgásállapottal.
        Assert.Equal([(1, "Mangó"), (2, "Kagyló"), (3, "Kagyló v1")], data.Characters.Select(c => (c.Id, c.Name)));
        Assert.Equal(1, data.Character.ActiveCharacterId);
        Assert.All(data.Characters, c =>
            Assert.Equal(4, data.MovementAnimations.Count(m => m.CharacterId == c.Id)));

        // A felhasználó mozgásbeállítása az 1-es karakteré lett, változatlanul.
        var walking = data.MovementAnimations.Single(m => m.CharacterId == 1 && m.MovementState == MovementState.Walking);
        Assert.Equal((106, 12.0), (walking.AnimationSourceId, walking.FramesPerSecond));

        // Kagyló karakterei a saját képeiket kapták.
        Assert.Equal(105, data.MovementAnimations.Single(m => m.CharacterId == 2 && m.MovementState == MovementState.Idle).AnimationSourceId);
        Assert.Equal(101, data.MovementAnimations.Single(m => m.CharacterId == 3 && m.MovementState == MovementState.Idle).AnimationSourceId);

        // Útvonalak: relatív és abszolút is az új mappákra mutat; a nevek rövidültek.
        string PathOf(int id) => data.AnimationSources.Single(s => s.Id == id).Path;
        Assert.Equal("C:\\Repo\\assets\\characters\\mango\\idle", PathOf(201));
        Assert.Equal("characters/mango/walking", PathOf(2));
        Assert.Equal("characters/mango/overlays/kis_tuz", PathOf(5));
        Assert.Equal("characters/kagylo/idle", PathOf(105));
        Assert.Equal("characters/kagylo_v1/idle", PathOf(101));
        Assert.Equal("characters/kagylo/actions/elejt", PathOf(114));
        Assert.Equal("characters/mango/overlays/sajat", PathOf(200));
        Assert.Equal("Kagyló – Idle", data.AnimationSources.Single(s => s.Id == 105).Name);

        // Az akciók Kagylóéi, a beállításaik megmaradtak.
        Assert.All(data.CharacterActions, a => Assert.Equal(KagyloDefaults.KagyloCharacterId, a.CharacterId));
        var drop = data.CharacterActions.Single(a => a.Id == 1);
        Assert.Equal((true, 99), (drop.IsEnabled, drop.ChancePercent));
        Assert.DoesNotContain(result.DroppedItems, d => d.Kind != Validation.ConfigurationItemKind.AnimationSource);
    }

    [Fact]
    public async Task OldDatabaseUsedAsTheOtter_MakesKagyloActive_AndGivesMangoItsImagesBack()
    {
        // Mint az exe és a tesztindító adatbázisa: a szállított „Alap – …” forrásokat a vidra képeire állították át.
        CreateOldDatabase(
            "UPDATE AnimationSource SET Path = 'characters/kagylo/v2/' || lower(substr(Name, 8)) WHERE Id IN (1, 2, 3, 4)",
            "UPDATE CharacterAction SET IsEnabled = 1");

        var data = (await new SqliteConfigurationStore(_databasePath).LoadAsync()).Data;

        Assert.Equal(KagyloDefaults.KagyloCharacterId, data.Character.ActiveCharacterId);
        Assert.Equal(
            ["characters/mango/idle", "characters/mango/walking", "characters/mango/falling", "characters/mango/dragging"],
            new[] { 1, 2, 3, 4 }.Select(id => data.AnimationSources.Single(s => s.Id == id).Path));
        Assert.All(data.CharacterActions, a => Assert.True(a.IsEnabled));
    }

    [Fact]
    public async Task Migrated_ShippedImages_AllExist()
    {
        CreateOldDatabase();

        var data = (await new SqliteConfigurationStore(_databasePath, mediaValidator: new Validation.MediaValidator()).LoadAsync()).Data;

        Assert.Equal(KagyloDefaults.CreateSources().Count + 14, data.AnimationSources.Count);
    }
}
