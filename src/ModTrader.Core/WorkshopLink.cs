using System.Text.RegularExpressions;

namespace ModTrader;

/// <summary>
/// Turns what a player pastes (a Workshop page link, a <c>steam://</c> link or a bare id) into a Workshop item id.
/// </summary>
public static partial class WorkshopLink
{
    /// <summary>
    /// The item id in <paramref name="text"/>, or null when it holds none.
    /// </summary>
    public static ulong? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        string trimmed = text.Trim();
        if (BareId().IsMatch(trimmed)) return ToId(trimmed);

        var match = IdParameter().Match(trimmed);
        if (match.Success) return ToId(match.Groups["id"].Value);

        match = SteamUrl().Match(trimmed);
        return match.Success ? ToId(match.Groups["id"].Value) : null;
    }

    /// <summary>
    /// Every id in <paramref name="text"/>, one link or id per line or separated by spaces or commas, without repeats, in order.
    /// </summary>
    public static IReadOnlyList<ulong> ParseMany(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];

        var ids = new List<ulong>();
        foreach (string part in text.Split([' ', '\t', '\r', '\n', ','], StringSplitOptions.RemoveEmptyEntries))
            if (Parse(part) is { } id && !ids.Contains(id)) ids.Add(id);
        return ids;
    }

    /// <summary>
    /// The id, or null when it is zero or too large.
    /// </summary>
    static ulong? ToId(string digits) => ulong.TryParse(digits, out ulong id) && id > 0 ? id : null;

    [GeneratedRegex(@"^\d{1,20}$")]
    private static partial Regex BareId();

    [GeneratedRegex(@"^https?://(www\.)?steamcommunity\.com/(sharedfiles|workshop)/filedetails/?\?(.*&)?id=(?<id>\d{1,20})(&|#|$)",
        RegexOptions.IgnoreCase)]
    private static partial Regex IdParameter();

    [GeneratedRegex(@"^steam://(openurl/https?://steamcommunity\.com/sharedfiles/filedetails/\?id=|url/CommunityFilePage/)(?<id>\d{1,20})/?$",
        RegexOptions.IgnoreCase)]
    private static partial Regex SteamUrl();
}
