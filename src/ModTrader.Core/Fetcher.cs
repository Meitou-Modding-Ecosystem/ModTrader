namespace ModTrader;

/// <summary>
/// Questions the fetcher asks the player before it changes anything they may not expect.
/// </summary>
public interface IFetchQuestions
{
    /// <summary>
    /// The mod carries code that Meitou will run (a DLL or a code mod's manifest): install it anyway?
    /// </summary>
    Task<bool> AllowCodeAsync(WorkshopItemInfo item);

    /// <summary>
    /// The mods folder already has a <paramref name="modName"/> folder that the app did not put there for this item: replace it?
    /// </summary>
    Task<bool> ReplaceFolderAsync(WorkshopItemInfo item, string modName);
}

/// <summary>
/// The result of one fetch.
/// </summary>
/// <param name="Entry">The library entry made or updated; null when nothing was installed.</param>
/// <param name="Problem">Why nothing was installed; null on success or when the player said no.</param>
public sealed record FetchResult(LibraryEntry? Entry, string? Problem)
{
    /// <summary>
    /// The player said no to a question.
    /// </summary>
    public static FetchResult Declined { get; } = new(null, null);
}

/// <summary>
/// Fetches Workshop items into the mods folder and keeps the library. Each fetch: the item's details from Steam's public API (it must be a
/// public Kenshi item), an anonymous SteamCMD download, the questions, the copy, the library saved.
/// </summary>
public sealed class Fetcher(SteamWorkshopApi workshop, SteamCmd steamCmd, Library library, string libraryPath)
{
    /// <summary>
    /// The library.
    /// </summary>
    public Library Library { get; } = library;

    /// <summary>
    /// Fetches item <paramref name="id"/> into <paramref name="modsFolder"/>: a new mod, or the Workshop's newest version of one in the library.
    /// </summary>
    public async Task<FetchResult> FetchAsync(ulong id, string modsFolder, IFetchQuestions questions, Action<string>? output,
        CancellationToken cancel)
    {
        var item = (await workshop.GetDetailsAsync([id], cancel))[0];
        if (!item.Found) return new FetchResult(null, $"Steam has no public Workshop item {id}.");
        if (item.AppId != Kenshi.AppId) return new FetchResult(null, $"\"{item.Title}\" is not a Kenshi mod.");

        var downloaded = await steamCmd.DownloadItemAsync(id, output, cancel);
        if (!downloaded.Downloaded) return new FetchResult(null, $"SteamCMD could not download \"{item.Title}\": {downloaded.Error ?? "no answer"}.");

        try
        {
            return await InstallAsync(item, downloaded.Folder!, modsFolder, questions);
        }
        finally
        {
            steamCmd.DeleteItem(id);
        }
    }

    /// <summary>
    /// Asks the questions, copies the item into the mods folder and records it.
    /// </summary>
    internal async Task<FetchResult> InstallAsync(WorkshopItemInfo item, string itemFolder, string modsFolder, IFetchQuestions questions)
    {
        if (ModInstaller.ModName(itemFolder) is not { } name) return new FetchResult(null, $"\"{item.Title}\" has no .mod file.");

        var existing = Library.Find(item.Id);
        bool runsCode = ModInstaller.RunsCode(itemFolder);
        if (runsCode && existing is not { RunsCode: true } && !await questions.AllowCodeAsync(item)) return FetchResult.Declined;
        if (!Owns(existing, name, modsFolder) && !await questions.ReplaceFolderAsync(item, name)) return FetchResult.Declined;

        ModInstaller.Install(itemFolder, modsFolder, name);
        if (existing is not null && !ModInstaller.SameFolder(modsFolder, existing.ModName, name) && !HeldByOther(existing, modsFolder))
            ModInstaller.Remove(modsFolder, existing.ModName);

        var entry = existing ?? new LibraryEntry { Id = item.Id };
        entry.Title = item.Title;
        entry.ModName = name;
        entry.Version = item.Updated;
        entry.InstalledAt = DateTimeOffset.UtcNow;
        entry.PreviewUrl = item.PreviewUrl;
        entry.RunsCode = runsCode;
        entry.Size = item.Size;
        if (existing is null) Library.Mods.Add(entry);
        Save();
        return new FetchResult(entry, null);
    }

    /// <summary>
    /// Whether the app may write <c>mods/&lt;name&gt;</c> without asking: nothing is there, or this item's own entry put it there. Another
    /// item's entry with the same folder name, or a folder the player made, needs a yes.
    /// </summary>
    bool Owns(LibraryEntry? existing, string name, string modsFolder)
    {
        if (!Directory.Exists(ModInstaller.Target(modsFolder, name))) return true;
        if (Library.Mods.Any(m => m != existing && ModInstaller.SameFolder(modsFolder, m.ModName, name))) return false;
        return existing is not null && ModInstaller.SameFolder(modsFolder, existing.ModName, name);
    }

    /// <summary>
    /// Whether another entry's folder is <paramref name="entry"/>'s too (the player let another item replace it), so deleting it for
    /// <paramref name="entry"/> would delete the other item's mod.
    /// </summary>
    bool HeldByOther(LibraryEntry entry, string modsFolder) =>
        Library.Mods.Any(m => m != entry && ModInstaller.SameFolder(modsFolder, m.ModName, entry.ModName));

    /// <summary>
    /// The Workshop's details of every mod in the library, by id; empty when Steam cannot be reached.
    /// </summary>
    public async Task<IReadOnlyDictionary<ulong, WorkshopItemInfo>> CheckAsync(CancellationToken cancel)
    {
        var ids = Library.Mods.Select(m => m.Id).ToList();
        if (ids.Count == 0) return new Dictionary<ulong, WorkshopItemInfo>();

        var details = await workshop.GetDetailsAsync(ids, cancel);
        return details.ToDictionary(d => d.Id);
    }

    /// <summary>
    /// Deletes the mod's folder (when <paramref name="deleteFolder"/>) and forgets it.
    /// </summary>
    public void Remove(LibraryEntry entry, string? modsFolder, bool deleteFolder)
    {
        if (deleteFolder && modsFolder is not null && !HeldByOther(entry, modsFolder)) ModInstaller.Remove(modsFolder, entry.ModName);
        Library.Mods.Remove(entry);
        Save();
    }

    /// <summary>
    /// Writes the library.
    /// </summary>
    public void Save() => Library.Save(libraryPath);
}
