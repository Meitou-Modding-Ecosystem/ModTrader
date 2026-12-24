using System.Text.RegularExpressions;

namespace ModTrader;

/// <summary>
/// What SteamCMD's output says about one <c>workshop_download_item</c>.
/// </summary>
/// <param name="Folder">Where SteamCMD put the item, on success.</param>
/// <param name="Error">SteamCMD's reason, on failure.</param>
/// <param name="LoginFailed">Whether the anonymous login itself failed, which is Steam's servers (for example <c>Try another CM</c>).</param>
public sealed record SteamCmdOutcome(string? Folder, string? Error, bool LoginFailed = false)
{
    /// <summary>
    /// Whether the item was downloaded.
    /// </summary>
    public bool Downloaded => Folder is not null;

    /// <summary>
    /// Neither a success nor a failure line: SteamCMD only updated itself and quit, which it does on its first run.
    /// </summary>
    public bool NoAnswer => Folder is null && Error is null;

    /// <summary>
    /// Whether one more run may succeed: no answer, or a failed login (Steam's servers, never the item).
    /// </summary>
    public bool WorthRetrying => NoAnswer || LoginFailed;
}

/// <summary>
/// Reads SteamCMD's output lines. Success: <c>Success. Downloaded item 3845645473 to "C:\...\3845645473" (681863 bytes)</c>; failure:
/// <c>ERROR! Download item 3845645473 failed (Failure).</c>, or a login line such as <c>FAILED (No Connection)</c>.
/// </summary>
public static partial class SteamCmdOutput
{
    /// <summary>
    /// The outcome for item <paramref name="id"/>.
    /// </summary>
    public static SteamCmdOutcome Parse(IEnumerable<string> lines, ulong id)
    {
        string? loginError = null;
        foreach (string raw in lines)
        {
            string line = raw.Trim();
            var success = Downloaded().Match(line);
            if (success.Success && success.Groups["id"].Value == id.ToString()) return new SteamCmdOutcome(success.Groups["path"].Value, null);

            var failure = Failed().Match(line);
            if (failure.Success && failure.Groups["id"].Value == id.ToString()) return new SteamCmdOutcome(null, failure.Groups["reason"].Value);

            var login = LoginFailed().Match(line);
            if (login.Success) loginError ??= $"Steam login failed ({login.Groups["reason"].Value})";
        }
        return new SteamCmdOutcome(null, loginError, loginError is not null);
    }

    [GeneratedRegex(@"^Success\. Downloaded item (?<id>\d+) to ""(?<path>[^""]+)""")]
    private static partial Regex Downloaded();

    [GeneratedRegex(@"^ERROR! (Download item|Timeout downloading item) (?<id>\d+)( failed)? ?\(?(?<reason>[^)]*)\)?")]
    private static partial Regex Failed();

    [GeneratedRegex(@"FAILED \((?<reason>[^)]+)\)")]
    private static partial Regex LoginFailed();
}
