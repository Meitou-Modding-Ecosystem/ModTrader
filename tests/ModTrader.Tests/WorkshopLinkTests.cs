namespace ModTrader.Tests;

public class WorkshopLinkTests
{
    [Theory]
    [InlineData("3845645473", 3845645473UL)]
    [InlineData("  3845645473 ", 3845645473UL)]
    [InlineData("https://steamcommunity.com/sharedfiles/filedetails/?id=3845645473", 3845645473UL)]
    [InlineData("https://steamcommunity.com/sharedfiles/filedetails/?id=3845645473&searchtext=races", 3845645473UL)]
    [InlineData("https://steamcommunity.com/sharedfiles/filedetails/?l=german&id=1874404027", 1874404027UL)]
    [InlineData("http://www.steamcommunity.com/workshop/filedetails/?id=1874404027", 1874404027UL)]
    [InlineData("steam://url/CommunityFilePage/1874404027", 1874404027UL)]
    [InlineData("steam://openurl/https://steamcommunity.com/sharedfiles/filedetails/?id=1874404027", 1874404027UL)]
    public void Reads_the_id(string text, ulong id) => Assert.Equal(id, WorkshopLink.Parse(text));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("not a link")]
    [InlineData("https://evil.example/sharedfiles/filedetails/?id=3845645473")]
    [InlineData("https://steamcommunity.com.evil.example/sharedfiles/filedetails/?id=3845645473")]
    [InlineData("https://steamcommunity.com/sharedfiles/filedetails/?xid=3845645473")]
    [InlineData("99999999999999999999999")]
    public void Refuses_what_is_not_a_workshop_item(string? text) => Assert.Null(WorkshopLink.Parse(text));

    [Fact]
    public void Reads_several_links_once_each()
    {
        string text = "3845645473\nhttps://steamcommunity.com/sharedfiles/filedetails/?id=1874404027, 3845645473 junk";
        Assert.Equal([3845645473UL, 1874404027UL], WorkshopLink.ParseMany(text));
    }
}
