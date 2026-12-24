namespace ModTrader;

/// <summary>
/// Copies a downloaded Workshop item into the mods folder as <c>mods/&lt;name&gt;/</c>, named after its <c>.mod</c> file, which is where Meitou
/// (and Kenshi) look for a local mod. An update replaces the folder whole, so files the new version dropped do not linger, and a failed copy
/// leaves the old version in place.
/// </summary>
public static class ModInstaller
{
    /// <summary>
    /// Starts the names of the app's own temporary folders in the mods folder; Meitou skips them, as they hold no mod named like the folder.
    /// </summary>
    const string TemporaryPrefix = ".modtrader-";

    /// <summary>
    /// The mod's name: its first <c>.mod</c> file at the item's top level in ordinal order (the one the game takes), without the extension.
    /// Null when the item has none or its name could not be a folder.
    /// </summary>
    public static string? ModName(string itemFolder)
    {
        if (!Directory.Exists(itemFolder)) return null;

        string? file = Directory.EnumerateFiles(itemFolder, "*.mod")
            .Where(f => Path.GetExtension(f).Equals(".mod", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal)
            .FirstOrDefault();
        string? name = file is null ? null : Path.GetFileNameWithoutExtension(file);
        return IsSafeName(name) ? name : null;
    }

    /// <summary>
    /// Whether <paramref name="name"/> can be a folder in the mods folder and nothing else: not empty, no path parts, not hidden.
    /// </summary>
    public static bool IsSafeName(string? name) =>
        !string.IsNullOrWhiteSpace(name)
        && name.Trim() == name
        && !name.StartsWith('.')
        && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
        && name.IndexOfAny(['/', '\\', ':']) < 0;

    /// <summary>
    /// Whether the item carries code that Meitou runs: a code mod's <c>meitou.json</c> or any DLL.
    /// </summary>
    public static bool RunsCode(string itemFolder) =>
        File.Exists(Path.Combine(itemFolder, "meitou.json"))
        || Directory.EnumerateFiles(itemFolder, "*.dll", SearchOption.AllDirectories).Any();

    /// <summary>
    /// The folder a mod of this name has in <paramref name="modsFolder"/>.
    /// </summary>
    public static string Target(string modsFolder, string name) => Path.Combine(modsFolder, name);

    /// <summary>
    /// Whether <c>mods/&lt;a&gt;</c> and <c>mods/&lt;b&gt;</c> are one folder: the same name, or names differing only in case on a file system
    /// that ignores case (Windows), where both names open the one folder and no folder has each name of its own.
    /// </summary>
    public static bool SameFolder(string modsFolder, string a, string b)
    {
        if (a == b) return true;
        if (!a.Equals(b, StringComparison.OrdinalIgnoreCase)) return false;
        if (!Directory.Exists(Target(modsFolder, a)) || !Directory.Exists(Target(modsFolder, b))) return false;

        var names = Directory.EnumerateDirectories(modsFolder).Select(Path.GetFileName).ToHashSet(StringComparer.Ordinal);
        return !(names.Contains(a) && names.Contains(b));
    }

    /// <summary>
    /// Copies <paramref name="itemFolder"/> to <c>mods/&lt;name&gt;</c>, replacing what is there. The copy goes to a temporary folder first;
    /// only when it is complete is the old folder moved aside, the new one moved in and the old one deleted.
    /// </summary>
    public static void Install(string itemFolder, string modsFolder, string name)
    {
        if (!IsSafeName(name)) throw new ArgumentException($"'{name}' cannot be a mod folder name.", nameof(name));

        Directory.CreateDirectory(modsFolder);
        string target = Target(modsFolder, name);
        string staging = Path.Combine(modsFolder, TemporaryPrefix + "new-" + Guid.NewGuid().ToString("N"));
        string old = Path.Combine(modsFolder, TemporaryPrefix + "old-" + Guid.NewGuid().ToString("N"));
        try
        {
            CopyTree(itemFolder, staging);
            if (Directory.Exists(target)) Directory.Move(target, old);
            Directory.Move(staging, target);
        }
        catch
        {
            if (!Directory.Exists(target) && Directory.Exists(old)) Directory.Move(old, target);
            throw;
        }
        finally
        {
            DeleteQuietly(staging);
            DeleteQuietly(old);
        }
    }

    /// <summary>
    /// Deletes <c>mods/&lt;name&gt;</c>.
    /// </summary>
    public static void Remove(string modsFolder, string name)
    {
        if (!IsSafeName(name)) throw new ArgumentException($"'{name}' cannot be a mod folder name.", nameof(name));

        string target = Target(modsFolder, name);
        if (Directory.Exists(target)) Directory.Delete(target, true);
    }

    /// <summary>
    /// Copies files and folders, skipping links, so nothing outside the item is ever copied.
    /// </summary>
    static void CopyTree(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var entry in new DirectoryInfo(from).EnumerateFileSystemInfos())
        {
            if (entry.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;

            string destination = Path.Combine(to, entry.Name);
            if (entry is DirectoryInfo folder) CopyTree(folder.FullName, destination);
            else ((FileInfo)entry).CopyTo(destination, overwrite: false);
        }
    }

    /// <summary>
    /// Deletes a temporary folder, ignoring a failure (a file held open): it is only left behind, hidden by its name.
    /// </summary>
    static void DeleteQuietly(string folder)
    {
        try
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Left behind; Meitou ignores it.
        }
    }
}
