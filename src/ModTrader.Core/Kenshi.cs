namespace ModTrader;

/// <summary>
/// Facts about Kenshi that the app relies on.
/// </summary>
public static class Kenshi
{
    /// <summary>
    /// Kenshi's Steam app id: every Workshop item the app fetches must belong to it.
    /// </summary>
    public const uint AppId = 233860;

    /// <summary>
    /// The Workshop page of an item.
    /// </summary>
    public static Uri WorkshopPage(ulong id) => new($"https://steamcommunity.com/sharedfiles/filedetails/?id={id}");
}
