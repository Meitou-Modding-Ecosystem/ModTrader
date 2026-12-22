using System.Diagnostics;

namespace ModTrader.App;

/// <summary>
/// Opens web pages and folders with the system's own handler.
/// </summary>
static class Links
{
    /// <summary>
    /// Opens <paramref name="target"/> (an https address or a folder) in the default browser or file manager.
    /// </summary>
    public static void Open(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            // Nothing to open it with; the player can copy the address from the row.
        }
    }
}
