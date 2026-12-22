namespace ModTrader.Tests;

public class SteamCmdOutputTests
{
    [Fact]
    public void Reads_a_download()
    {
        string[] lines =
        [
            "Redirecting stderr to 'C:\\x\\logs\\stderr.txt'",
            "Logging in user 'anonymous' to Steam Public...OK",
            "Downloading item 3845645473 ...",
            "Success. Downloaded item 3845645473 to \"C:\\x\\downloads\\steamapps\\workshop\\content\\233860\\3845645473\" (681863 bytes) ",
        ];

        var outcome = SteamCmdOutput.Parse(lines, 3845645473);

        Assert.True(outcome.Downloaded);
        Assert.EndsWith("3845645473", outcome.Folder);
    }

    [Fact]
    public void Reads_a_failure()
    {
        var outcome = SteamCmdOutput.Parse(["ERROR! Download item 42 failed (Failure)."], 42);

        Assert.False(outcome.Downloaded);
        Assert.Equal("Failure", outcome.Error);
    }

    [Fact]
    public void Reads_a_login_failure() =>
        Assert.Equal("Steam login failed (No Connection)", SteamCmdOutput.Parse(["Logging in user 'anonymous' to Steam Public...FAILED (No Connection)"], 42).Error);

    [Fact]
    public void A_busy_server_login_is_worth_retrying()
    {
        var outcome = SteamCmdOutput.Parse(["Logging in user 'anonymous' [U:1:0] to Steam Public...FAILED (Try another CM)"], 42);
        Assert.Equal("Steam login failed (Try another CM)", outcome.Error);
        Assert.True(outcome.WorthRetrying);
    }

    [Fact]
    public void A_failed_item_is_not_retried() =>
        Assert.False(SteamCmdOutput.Parse(["ERROR! Download item 42 failed (Failure)."], 42).WorthRetrying);

    [Fact]
    public void A_self_update_alone_is_no_answer() =>
        Assert.True(SteamCmdOutput.Parse(["[ 99%] Downloading update...", "Update complete, launching Steamcmd..."], 42).NoAnswer);

    [Fact]
    public void Ignores_another_items_lines() =>
        Assert.True(SteamCmdOutput.Parse(["Success. Downloaded item 7 to \"C:\\a\\7\" (1 bytes)"], 42).NoAnswer);
}
