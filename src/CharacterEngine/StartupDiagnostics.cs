namespace CharacterEngine;

using System.Globalization;
using System.IO;
using System.Text;
using ConfigurationEngine;
using ConfigurationEngine.Media;
using MonkeyStack.Core.Character;

/// <summary>
/// Rövid diagnosztika a futó konfigurációról (docs/single_exe.md, "Diagnosztika"): melyik adatbázis, melyik karakter
/// aktív, a mozgásállapotok forrásai, létezik-e a mappájuk, hány képkocka töltődött be, és mi nem tölthető be. Minden
/// (újra)betöltés után felülíródik, így mindig a legutóbbi állapotot mutatja. Hibát nem dob: a diagnosztika nem
/// akadályozhatja az alkalmazást.
/// </summary>
public static class StartupDiagnostics
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    /// <summary>Megírja a naplót a <paramref name="logPath"/> fájlba.</summary>
    public static async Task WriteAsync(string logPath, string databasePath, ConfigurationService service, string assetsDirectory)
    {
        await Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            var text = new StringBuilder();
            void Line(string s) => text.AppendLine(s);

            Line($"Idő: {DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}");
            Line($"Exe: {Environment.ProcessPath} ({File.GetLastWriteTime(Environment.ProcessPath ?? string.Empty):yyyy-MM-dd HH:mm})");
            Line($"Képek (assets): {assetsDirectory} (létezik: {Directory.Exists(assetsDirectory)})");
            Line($"Adatbázis: {databasePath}");

            var loaded = await service.LoadAsync().ConfigureAwait(false);
            var data = loaded.Data;
            var active = data.Characters.FirstOrDefault(c => c.Id == data.Character.ActiveCharacterId);
            Line($"Aktív karakter: {data.Character.ActiveCharacterId} {active?.Name ?? "(nincs)"}; karakterek: " +
                 string.Join(", ", data.Characters.Select(c => $"{c.Id} {c.Name}")));

            var resolver = new MediaPathResolver(assetsDirectory);
            foreach (var state in Enum.GetValues<MovementState>())
            {
                var row = data.MovementAnimations.FirstOrDefault(m => m.CharacterId == data.Character.ActiveCharacterId && m.MovementState == state);
                var source = row is null ? null : data.AnimationSources.FirstOrDefault(s => s.Id == row.AnimationSourceId);
                string resolved;
                try
                {
                    resolved = source is null ? "-" : resolver.Resolve(source.Path);
                }
                catch (Exception ex)
                {
                    resolved = "hibás útvonal: " + ex.Message;
                }

                var shown = service.GetMovementAnimation(state);
                Line($"{state}: forrás {source?.Id} „{source?.Name}” = {source?.Path} -> {resolved} " +
                     $"(mappa létezik: {Directory.Exists(resolved) || File.Exists(resolved)}); betöltve: {shown?.FrameCount ?? 0} képkocka");
            }

            foreach (var failure in service.MediaLoadFailures)
            {
                Line($"Nem tölthető be: {failure.AnimationSourceId} „{failure.SourceName}”: {failure.Message}");
            }

            foreach (var dropped in loaded.DroppedItems)
            {
                Line($"Betöltéskor kimaradt: {dropped.Kind} {dropped.ItemKey} {dropped.DisplayName}");
            }

            Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
            await File.WriteAllTextAsync(logPath, text.ToString(), Encoding.UTF8).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            try
            {
                await File.WriteAllTextAsync(logPath, "A diagnosztika nem készült el: " + ex, Encoding.UTF8).ConfigureAwait(false);
            }
            catch (IOException)
            {
            }
        }
        finally
        {
            Gate.Release();
        }
    }
}
