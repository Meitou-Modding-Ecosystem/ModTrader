namespace ModTrader;

/// <summary>
/// How a fetched mod stands against the Workshop.
/// </summary>
public enum ModState
{
    /// <summary>
    /// Not checked against the Workshop yet.
    /// </summary>
    Unchecked,

    /// <summary>
    /// The installed version is the Workshop's newest.
    /// </summary>
    UpToDate,

    /// <summary>
    /// The Workshop has a newer version.
    /// </summary>
    UpdateAvailable,

    /// <summary>
    /// Its folder is gone from the mods folder.
    /// </summary>
    Missing,

    /// <summary>
    /// The Workshop no longer offers it publicly.
    /// </summary>
    Unavailable,
}

/// <summary>
/// Works out a <see cref="ModState"/>.
/// </summary>
public static class ModStates
{
    /// <summary>
    /// The state of <paramref name="entry"/> given the Workshop's details (null: not checked) and the mods folder.
    /// </summary>
    public static ModState Of(LibraryEntry entry, WorkshopItemInfo? latest, string? modsFolder)
    {
        if (modsFolder is not null && !Directory.Exists(ModInstaller.Target(modsFolder, entry.ModName))) return ModState.Missing;
        if (latest is null) return ModState.Unchecked;
        if (!latest.IsKenshiItem) return ModState.Unavailable;
        return latest.Updated > entry.Version ? ModState.UpdateAvailable : ModState.UpToDate;
    }
}
