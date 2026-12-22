namespace ModTrader;

/// <summary>
/// Where the app keeps its files: <c>%LocalAppData%\ModTrader</c> on Windows, <c>~/.local/share/ModTrader</c> on Linux.
/// </summary>
public static class AppFolders
{
    /// <summary>
    /// The app's folder.
    /// </summary>
    public static string Root { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ModTrader");

    /// <summary>
    /// The library file.
    /// </summary>
    public static string LibraryFile => Path.Combine(Root, "library.json");

    /// <summary>
    /// The app's own SteamCMD.
    /// </summary>
    public static string SteamCmd => Path.Combine(Root, "steamcmd");
}
