namespace ModTrader;

/// <summary>
/// What Steam says about a Workshop item.
/// </summary>
/// <param name="Id">The item's id.</param>
/// <param name="Found">Whether Steam knows a public item with this id.</param>
/// <param name="AppId">The game the item belongs to.</param>
/// <param name="Title">The item's title.</param>
/// <param name="Updated">When the item's files were last updated on the Workshop.</param>
/// <param name="PreviewUrl">Its preview picture, when it has one.</param>
/// <param name="Size">The size of its files in bytes.</param>
public sealed record WorkshopItemInfo(ulong Id, bool Found, uint AppId, string Title, DateTimeOffset Updated, string? PreviewUrl, long Size)
{
    /// <summary>
    /// Whether the item can be fetched: public and Kenshi's.
    /// </summary>
    public bool IsKenshiItem => Found && AppId == Kenshi.AppId;
}
