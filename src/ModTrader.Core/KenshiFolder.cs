using System.Text.Json;
using System.Text.RegularExpressions;

namespace ModTrader;

/// <summary>
/// Finds the Kenshi folder whose <c>mods</c> folder Meitou loads mods from: first the one Meitou's launcher was set to, then the usual
/// Steam and GOG places.
/// </summary>
public static partial class KenshiFolder
{
    /// <summary>
    /// Whether <paramref name="path"/> is a Kenshi folder (it holds <c>data/gamedata.base</c>).
    /// </summary>
    public static bool IsValid(string? path) =>
        !string.IsNullOrWhiteSpace(path) && File.Exists(Path.Combine(path, "data", "gamedata.base"));

    /// <summary>
    /// The <c>mods</c> folder of a Kenshi folder: Meitou loads <c>mods/&lt;name&gt;/&lt;name&gt;.mod</c> from it, as Kenshi does.
    /// </summary>
    public static string ModsFolder(string kenshi) => Path.Combine(kenshi, "mods");

    /// <summary>
    /// The first Kenshi folder found, or null.
    /// </summary>
    public static string? Find() => Candidates().FirstOrDefault(IsValid);

    /// <summary>
    /// Every place a Kenshi folder may be, best first.
    /// </summary>
    public static IEnumerable<string> Candidates()
    {
        if (MeitouLauncherChoice(MeitouLauncherFile()) is { } meitou) yield return meitou;
        if (Environment.GetEnvironmentVariable("KENSHI_PATH") is { Length: > 0 } variable) yield return variable;

        foreach (string steamapps in SteamLibraries()) yield return Path.Combine(steamapps, "common", "Kenshi");
        foreach (string gog in GogFolders()) yield return gog;
    }

    /// <summary>
    /// Meitou's launcher settings: <c>launcher.json</c> in <c>%LocalAppData%\Meitou</c> (Windows), <c>~/.local/share/Meitou</c> (Linux) or
    /// <c>~/Library/Application Support/Meitou</c> (macOS).
    /// </summary>
    static string MeitouLauncherFile() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Meitou", "launcher.json");

    /// <summary>
    /// The Kenshi folder chosen in Meitou's launcher (its <c>KenshiPath</c> setting), or null when it has none.
    /// </summary>
    internal static string? MeitouLauncherChoice(string launcherJson)
    {
        try
        {
            if (!File.Exists(launcherJson)) return null;

            using var doc = JsonDocument.Parse(File.ReadAllText(launcherJson));
            return doc.RootElement.ValueKind == JsonValueKind.Object
                && doc.RootElement.TryGetProperty("KenshiPath", out var path)
                && path.ValueKind == JsonValueKind.String
                ? path.GetString()
                : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Every Steam library's <c>steamapps</c> folder, from the Steam client's <c>libraryfolders.vdf</c>.
    /// </summary>
    static IEnumerable<string> SteamLibraries()
    {
        foreach (string steam in SteamRoots())
        {
            string steamapps = Path.Combine(steam, "steamapps");
            yield return steamapps;

            string vdf = Path.Combine(steamapps, "libraryfolders.vdf");
            if (!File.Exists(vdf)) continue;

            string text;
            try
            {
                text = File.ReadAllText(vdf);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                continue;
            }
            foreach (string library in LibraryPaths(text)) yield return Path.Combine(library, "steamapps");
        }
    }

    /// <summary>
    /// The <c>"path"</c> values of a <c>libraryfolders.vdf</c>, with VDF's doubled backslashes made single.
    /// </summary>
    internal static IEnumerable<string> LibraryPaths(string vdf) =>
        VdfPath().Matches(vdf).Select(m => m.Groups["path"].Value.Replace(@"\\", @"\"));

    /// <summary>
    /// Where the Steam client may be installed.
    /// </summary>
    static IEnumerable<string> SteamRoots()
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (OperatingSystem.IsWindows())
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            if (key?.GetValue("SteamPath") is string path) yield return path.Replace('/', '\\');
            yield return @"C:\Program Files (x86)\Steam";
        }
        else if (OperatingSystem.IsMacOS()) yield return Path.Combine(home, "Library", "Application Support", "Steam");
        else
        {
            yield return Path.Combine(home, ".steam", "steam");
            yield return Path.Combine(home, ".local", "share", "Steam");
        }
    }

    /// <summary>
    /// GOG's install of Kenshi on Windows: the <c>PATH</c> of the GOG game named Kenshi in the registry, then the usual GOG folders.
    /// </summary>
    static IEnumerable<string> GogFolders()
    {
        if (!OperatingSystem.IsWindows()) yield break;

        using (var games = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\GOG.com\Games"))
            if (games is not null)
                foreach (string name in games.GetSubKeyNames())
                {
                    using var game = games.OpenSubKey(name);
                    if (game?.GetValue("GAMENAME") is string title && title.Equals("Kenshi", StringComparison.OrdinalIgnoreCase)
                        && game.GetValue("PATH") is string path)
                        yield return path;
                }

        yield return @"C:\GOG Games\Kenshi";
        yield return @"C:\Program Files (x86)\GOG Galaxy\Games\Kenshi";
    }

    [GeneratedRegex(@"""path""\s+""(?<path>(?:[^""\\]|\\.)*)""", RegexOptions.IgnoreCase)]
    private static partial Regex VdfPath();
}
