using System.Text.Json;
using System.Text.Json.Serialization;

namespace ModTrader;

/// <summary>
/// A mod the app fetched: which Workshop item it came from, the folder it went to and which Workshop version it is.
/// </summary>
public sealed class LibraryEntry
{
    /// <summary>
    /// The Workshop item's id.
    /// </summary>
    public ulong Id { get; set; }

    /// <summary>
    /// The item's title when it was fetched.
    /// </summary>
    public string Title { get; set; } = "";

    /// <summary>
    /// The mod's folder name in the mods folder (its <c>.mod</c> file's name).
    /// </summary>
    public string ModName { get; set; } = "";

    /// <summary>
    /// The Workshop's update time of the version installed: a newer one on the Workshop is an update.
    /// </summary>
    public DateTimeOffset Version { get; set; }

    /// <summary>
    /// When the app installed it.
    /// </summary>
    public DateTimeOffset InstalledAt { get; set; }

    /// <summary>
    /// The item's preview picture.
    /// </summary>
    public string? PreviewUrl { get; set; }

    /// <summary>
    /// Whether the mod carries code that Meitou runs.
    /// </summary>
    public bool RunsCode { get; set; }

    /// <summary>
    /// The item's size in bytes.
    /// </summary>
    public long Size { get; set; }
}

/// <summary>
/// Everything the app keeps: the Kenshi folder, whether the player agreed to download SteamCMD, and the mods fetched.
/// </summary>
public sealed class Library
{
    /// <summary>
    /// The file format, raised when it changes.
    /// </summary>
    public int Format { get; set; } = 1;

    /// <summary>
    /// The Kenshi folder chosen; null to look for one.
    /// </summary>
    public string? KenshiPath { get; set; }

    /// <summary>
    /// The player agreed to download Valve's SteamCMD.
    /// </summary>
    public bool SteamCmdAccepted { get; set; }

    /// <summary>
    /// The mods fetched, in the order they were added.
    /// </summary>
    public List<LibraryEntry> Mods { get; set; } = [];

    /// <summary>
    /// The entry for item <paramref name="id"/>.
    /// </summary>
    public LibraryEntry? Find(ulong id) => Mods.FirstOrDefault(m => m.Id == id);

    /// <summary>
    /// Reads <paramref name="path"/>; an empty library when it is missing or unreadable.
    /// </summary>
    public static Library Load(string path)
    {
        try
        {
            if (File.Exists(path)) return JsonSerializer.Deserialize(File.ReadAllText(path), LibraryJson.Default.Library) ?? new Library();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            // Unreadable: start empty rather than refuse to open. The mods themselves are untouched.
        }
        return new Library();
    }

    /// <summary>
    /// Writes <paramref name="path"/> through a temporary file, so a crash never leaves half a file.
    /// </summary>
    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(this, LibraryJson.Default.Library));
        File.Move(temporary, path, overwrite: true);
    }
}

/// <summary>
/// Source-generated JSON for <see cref="Library"/>, so the trimmed app needs no reflection.
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(Library))]
internal sealed partial class LibraryJson : JsonSerializerContext;
