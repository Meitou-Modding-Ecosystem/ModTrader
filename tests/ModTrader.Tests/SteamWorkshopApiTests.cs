namespace ModTrader.Tests;

public class SteamWorkshopApiTests
{
    const string Response = """
        {"response":{"result":1,"resultcount":3,"publishedfiledetails":[
          {"publishedfileid":"3845645473","result":1,"creator_app_id":233860,"consumer_app_id":233860,"title":"Meitou Races",
           "file_size":"681863","preview_url":"https://images.steamusercontent.com/ugc/1/abc/","time_updated":1766400000},
          {"publishedfileid":"111","result":9},
          {"publishedfileid":"222","result":1,"consumer_app_id":294100,"title":"A RimWorld mod","time_updated":1700000000,
           "preview_url":"http://insecure.example/p.png"}
        ]}}
        """;

    [Fact]
    public void Reads_items_in_the_order_asked()
    {
        var items = SteamWorkshopApi.Parse(Response, [222, 3845645473, 111, 333]);

        Assert.Equal([222UL, 3845645473UL, 111UL, 333UL], items.Select(i => i.Id));
        var races = items[1];
        Assert.True(races.IsKenshiItem);
        Assert.Equal("Meitou Races", races.Title);
        Assert.Equal(681863, races.Size);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1766400000), races.Updated);
        Assert.Equal("https://images.steamusercontent.com/ugc/1/abc/", races.PreviewUrl);
    }

    [Fact]
    public void Marks_missing_private_and_other_games_items()
    {
        var items = SteamWorkshopApi.Parse(Response, [222, 111, 333]);

        Assert.False(items[0].IsKenshiItem);
        Assert.True(items[0].Found);
        Assert.Null(items[0].PreviewUrl);
        Assert.False(items[1].Found);
        Assert.False(items[2].Found);
    }

    [Fact]
    public void Survives_an_empty_answer() => Assert.False(SteamWorkshopApi.Parse("{}", [5])[0].Found);
}
