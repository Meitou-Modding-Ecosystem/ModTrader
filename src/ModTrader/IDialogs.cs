namespace ModTrader.App;

/// <summary>
/// What the view models ask of the window.
/// </summary>
public interface IDialogs
{
    /// <summary>
    /// A yes/no question; true for yes.
    /// </summary>
    Task<bool> AskAsync(string title, string message, string yes, string no);

    /// <summary>
    /// A folder picked by the player; null when cancelled.
    /// </summary>
    Task<string?> PickFolderAsync(string title);
}
