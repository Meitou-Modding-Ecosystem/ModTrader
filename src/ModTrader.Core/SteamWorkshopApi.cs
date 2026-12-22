using System.Text.Json;

namespace ModTrader;

/// <summary>
/// Reads Workshop items' details from Steam's public Web API (<c>ISteamRemoteStorage/GetPublishedFileDetails</c>), which needs no key and no
/// account. Only public items are returned.
/// </summary>
public sealed class SteamWorkshopApi(HttpClient http)
{
    /// <summary>
    /// The endpoint.
    /// </summary>
    static readonly Uri Endpoint = new("https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/");

    /// <summary>
    /// The most items asked for in one request.
    /// </summary>
    const int BatchSize = 100;

    /// <summary>
    /// The details of each item in <paramref name="ids"/>, in the same order. An item Steam does not return as public comes back with
    /// <see cref="WorkshopItemInfo.Found"/> false.
    /// </summary>
    public async Task<IReadOnlyList<WorkshopItemInfo>> GetDetailsAsync(IReadOnlyList<ulong> ids, CancellationToken cancel)
    {
        var all = new List<WorkshopItemInfo>(ids.Count);
        for (int start = 0; start < ids.Count; start += BatchSize)
        {
            var batch = ids.Skip(start).Take(BatchSize).ToList();
            all.AddRange(await GetBatchAsync(batch, cancel));
        }
        return all;
    }

    /// <summary>
    /// One request for up to <see cref="BatchSize"/> items.
    /// </summary>
    async Task<IReadOnlyList<WorkshopItemInfo>> GetBatchAsync(IReadOnlyList<ulong> ids, CancellationToken cancel)
    {
        var form = new List<KeyValuePair<string, string>> { new("itemcount", ids.Count.ToString()) };
        for (int i = 0; i < ids.Count; i++) form.Add(new($"publishedfileids[{i}]", ids[i].ToString()));

        using var response = await http.PostAsync(Endpoint, new FormUrlEncodedContent(form), cancel);
        response.EnsureSuccessStatusCode();
        string json = await response.Content.ReadAsStringAsync(cancel);
        return Parse(json, ids);
    }

    /// <summary>
    /// The items in a response, in the order of <paramref name="ids"/>.
    /// </summary>
    internal static IReadOnlyList<WorkshopItemInfo> Parse(string json, IReadOnlyList<ulong> ids)
    {
        var found = new Dictionary<ulong, WorkshopItemInfo>();
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.TryGetProperty("response", out var response)
            && response.TryGetProperty("publishedfiledetails", out var details)
            && details.ValueKind == JsonValueKind.Array)
            foreach (var item in details.EnumerateArray())
                if (ParseItem(item) is { } info) found[info.Id] = info;

        return [.. ids.Select(id => found.GetValueOrDefault(id) ?? NotFound(id))];
    }

    /// <summary>
    /// One entry of <c>publishedfiledetails</c>; null when it has no readable id.
    /// </summary>
    static WorkshopItemInfo? ParseItem(JsonElement item)
    {
        if (!ulong.TryParse(Text(item, "publishedfileid"), out ulong id)) return null;
        if (Number(item, "result") != 1) return NotFound(id);

        var updated = DateTimeOffset.FromUnixTimeSeconds(Number(item, "time_updated"));
        string title = Text(item, "title") is { Length: > 0 } t ? t : $"Workshop item {id}";
        string? preview = Text(item, "preview_url") is { Length: > 0 } p && p.StartsWith("https://", StringComparison.Ordinal) ? p : null;
        return new WorkshopItemInfo(id, true, (uint)Number(item, "consumer_app_id"), title, updated, preview, Number(item, "file_size"));
    }

    /// <summary>
    /// An item Steam did not return.
    /// </summary>
    static WorkshopItemInfo NotFound(ulong id) => new(id, false, 0, $"Workshop item {id}", DateTimeOffset.MinValue, null, 0);

    /// <summary>
    /// A string property, which Steam sends for ids and sizes too; null when missing.
    /// </summary>
    static string? Text(JsonElement item, string name) => item.TryGetProperty(name, out var value)
        ? value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null,
        }
        : null;

    /// <summary>
    /// A number property sent as a number or a string; 0 when missing.
    /// </summary>
    static long Number(JsonElement item, string name) => long.TryParse(Text(item, name), out long n) ? n : 0;
}
