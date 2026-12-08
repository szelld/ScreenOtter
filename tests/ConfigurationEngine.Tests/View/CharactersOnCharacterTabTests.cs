namespace ConfigurationEngine.Tests.View;

using System.IO;
using ConfigurationEngine.Model;
using ConfigurationEngine.View;
using ConfigurationEngine.View.Fakes;
using ConfigurationEngine.View.Tabs;
using MonkeyStack.Core.Character;

/// <summary>
/// A karakterek a „Karakter” fülön (docs/configuration_engine/characters.md, "Konfigurációs ablak"): lista, felvétel
/// mappából, új karakter, átnevezés, aktívvá tétel, törlés, mentés. A minta konfigurációban csak Mangó van.
/// </summary>
public sealed class CharactersOnCharacterTabTests : IDisposable
{
    private static readonly string Assets = Path.Combine(AppContext.BaseDirectory, "assets");
    private readonly FakeConfigurationEditor _editor;
    private readonly TestBrowser _browser = new();
    private readonly ConfigurationWindowViewModel _viewModel;

    public CharactersOnCharacterTabTests()
    {
        var data = FakeConfigurationEditor.SampleData();
        data.AnimationSources.AddRange(KagyloDefaults.CreateSources());
        _editor = new FakeConfigurationEditor(data, droppedItems: []);
        _viewModel = new ConfigurationWindowViewModel(_editor, new AcceptingDialogs(), _browser);
    }

    private CharacterTabViewModel Tab => _viewModel.CharacterTab;

    public void Dispose() => _editor.Dispose();

    [Fact]
    public async Task Load_ListsTheCharacters_AndShowsTheActiveOnesMovement()
    {
        await _viewModel.LoadAsync();

        var mango = Assert.Single(Tab.Characters);
        Assert.Equal("Mangó (aktív)", mango.Label);
        Assert.Same(mango, Tab.SelectedCharacter);
        Assert.Equal("Mozgási animációk – Mangó", Tab.MovementTitle);
        Assert.Equal(Enum.GetValues<MovementState>(), Tab.MovementRows.Select(r => r.State));
        Assert.False(Tab.DeleteCharacterCommand.CanExecute(null)); // az aktív (és egyetlen) nem törölhető
        Assert.False(Tab.ActivateCommand.CanExecute(null));
    }

    [Fact]
    public async Task ImportFromFolder_AddsTheCharacter_SelectsIt_AndShowsItsMovement()
    {
        await _viewModel.LoadAsync();
        _browser.Folder = Path.Combine(Assets, "characters", "kagylo");

        Tab.ImportFolderCommand.Execute(null);

        Assert.Equal(2, Tab.Characters.Count);
        Assert.Equal("Kagylo", Tab.SelectedCharacter!.Character.Name);
        Assert.Contains("felvéve", Tab.Message);
        Assert.Equal(
            ["characters/kagylo/idle", "characters/kagylo/walking", "characters/kagylo/falling", "characters/kagylo/dragging"],
            Tab.MovementRows.Select(r => _viewModel.FindSource(r.Movement.AnimationSourceId)!.Path));
        Assert.True(_viewModel.IsDirty);
        Assert.Equal(0, _viewModel.ErrorCount);
    }

    [Fact]
    public async Task NewCharacter_RenameActivateAndSave()
    {
        await _viewModel.LoadAsync();

        Tab.NewCharacterCommand.Execute(null);
        var created = Tab.SelectedCharacter!;
        Assert.Equal("Új karakter", created.Character.Name);
        Assert.Equal(4, Tab.MovementRows.Count);

        created.Name.Text = "Pingvin";
        Tab.MovementRows.Single(r => r.State == MovementState.Idle).AnimationSourceId = 105;
        Tab.ActivateCommand.Execute(null);
        Assert.Equal("Pingvin (aktív)", created.Label);
        Assert.Equal("Mangó", Tab.Characters.Single(c => c.Character.Id == ConfigurationDefaults.MangoCharacterId).Label);

        Assert.True(await _viewModel.SaveAsync());

        var stored = (await _editor.LoadAsync()).Data;
        var pingvin = stored.Characters.Single(c => c.Name == "Pingvin");
        Assert.True(pingvin.Id > 0);
        Assert.Equal(pingvin.Id, stored.Character.ActiveCharacterId);
        Assert.Equal(105, stored.MovementAnimations.Single(m => m.CharacterId == pingvin.Id && m.MovementState == MovementState.Idle).AnimationSourceId);

        // Mentés után is Pingvin van kiválasztva, és az ő mozgása látszik.
        Assert.Equal("Pingvin", Tab.SelectedCharacter!.Character.Name);
    }

    [Fact]
    public async Task EmptyName_IsAnErrorOnTheCharacter()
    {
        await _viewModel.LoadAsync();
        Tab.NewCharacterCommand.Execute(null);

        Tab.SelectedCharacter!.Name.Text = " ";

        Assert.True(Tab.SelectedCharacter.HasAnyError);
        Assert.False(_viewModel.CanSave);
        Assert.Equal(ConfigurationWindowViewModel.CharacterTabIndex, ConfigurationWindowViewModel.TabOf(Validation.ConfigurationItemKind.Character));
    }

    [Fact]
    public async Task Delete_RemovesTheCharacterWithItsMovements_ButNotTheActiveOne()
    {
        await _viewModel.LoadAsync();
        Tab.NewCharacterCommand.Execute(null);
        var created = Tab.SelectedCharacter!;
        int id = created.Character.Id;
        Assert.True(Tab.DeleteCharacterCommand.CanExecute(null));

        Tab.DeleteCharacterCommand.Execute(null);

        Assert.Single(Tab.Characters);
        Assert.DoesNotContain(_viewModel.Data!.MovementAnimations, m => m.CharacterId == id);
        Assert.Equal("Mangó", Tab.SelectedCharacter!.Character.Name);
        Assert.Contains("törölve", Tab.Message);
    }

    [Fact]
    public async Task SwitchingTheSelection_ShowsThatCharactersMovement()
    {
        await _viewModel.LoadAsync();
        _browser.Folder = Path.Combine(Assets, "characters", "kagylo");
        Tab.ImportFolderCommand.Execute(null);

        Tab.SelectedCharacter = Tab.Characters.Single(c => c.Character.Name == "Mangó");

        Assert.Equal("Mozgási animációk – Mangó", Tab.MovementTitle);
        Assert.All(Tab.MovementRows, r => Assert.Equal(ConfigurationDefaults.MangoCharacterId, r.Movement.CharacterId));
    }

    private sealed class TestBrowser : IMediaBrowser
    {
        public string? Folder { get; set; }

        public string? PickFile(IReadOnlyCollection<string> extensions) => null;

        public string? PickFolder() => Folder;
    }

    private sealed class AcceptingDialogs : IUserDialogs
    {
        public bool Confirm(string title, string message) => true;

        public CloseDecision AskUnsavedChanges() => CloseDecision.Discard;
    }
}
