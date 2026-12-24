namespace ModTrader.Tests;

public class FetcherTests
{
    sealed class Answers(bool code, bool replace) : IFetchQuestions
    {
        public int CodeAsked { get; private set; }
        public int ReplaceAsked { get; private set; }

        public Task<bool> AllowCodeAsync(WorkshopItemInfo item)
        {
            CodeAsked++;
            return Task.FromResult(code);
        }

        public Task<bool> ReplaceFolderAsync(WorkshopItemInfo item, string modName)
        {
            ReplaceAsked++;
            return Task.FromResult(replace);
        }
    }

    static Fetcher NewFetcher(TempFolder temp)
    {
        var http = new HttpClient();
        return new Fetcher(new SteamWorkshopApi(http), new SteamCmd(Path.Combine(temp.Path, "steamcmd"), http), new Library(),
            Path.Combine(temp.Path, "library.json"));
    }

    static WorkshopItemInfo Item(ulong id, long updated) =>
        new(id, true, Kenshi.AppId, $"Item {id}", DateTimeOffset.FromUnixTimeSeconds(updated), null, 10);

    [Fact]
    public async Task Installs_records_and_updates_without_asking_again()
    {
        using var temp = new TempFolder();
        var fetcher = NewFetcher(temp);
        string mods = Path.Combine(temp.Path, "mods");
        temp.Write("v1/Races.mod", "1");
        temp.Write("v2/Races.mod", "2");
        var answers = new Answers(true, true);

        await fetcher.InstallAsync(Item(5, 100), Path.Combine(temp.Path, "v1"), mods, answers);
        var result = await fetcher.InstallAsync(Item(5, 200), Path.Combine(temp.Path, "v2"), mods, answers);

        Assert.Equal(0, answers.ReplaceAsked);
        Assert.Equal("2", File.ReadAllText(Path.Combine(mods, "Races", "Races.mod")));
        var entry = Assert.Single(Library.Load(Path.Combine(temp.Path, "library.json")).Mods);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(200), entry.Version);
        Assert.Same(fetcher.Library.Mods[0], result.Entry);
    }

    [Fact]
    public async Task Asks_before_replacing_a_folder_it_did_not_make()
    {
        using var temp = new TempFolder();
        var fetcher = NewFetcher(temp);
        string mods = Path.Combine(temp.Path, "mods");
        temp.Write("mods/Races/Races.mod", "mine");
        temp.Write("v1/Races.mod", "1");
        var answers = new Answers(true, false);

        var result = await fetcher.InstallAsync(Item(5, 100), Path.Combine(temp.Path, "v1"), mods, answers);

        Assert.Same(FetchResult.Declined, result);
        Assert.Equal(1, answers.ReplaceAsked);
        Assert.Equal("mine", File.ReadAllText(Path.Combine(mods, "Races", "Races.mod")));
        Assert.Empty(fetcher.Library.Mods);
    }

    [Fact]
    public async Task Asks_before_replacing_another_items_mod_of_the_same_name()
    {
        using var temp = new TempFolder();
        var fetcher = NewFetcher(temp);
        string mods = Path.Combine(temp.Path, "mods");
        temp.Write("a/Races.mod", "a");
        temp.Write("b/Races.mod", "b");
        var answers = new Answers(true, false);

        await fetcher.InstallAsync(Item(1, 100), Path.Combine(temp.Path, "a"), mods, answers);
        var result = await fetcher.InstallAsync(Item(2, 100), Path.Combine(temp.Path, "b"), mods, answers);

        Assert.Same(FetchResult.Declined, result);
        Assert.Equal("a", File.ReadAllText(Path.Combine(mods, "Races", "Races.mod")));
    }

    [Fact]
    public async Task Asks_about_code_once()
    {
        using var temp = new TempFolder();
        var fetcher = NewFetcher(temp);
        string mods = Path.Combine(temp.Path, "mods");
        temp.Write("v1/Code.mod");
        temp.Write("v1/Code.dll");
        var no = new Answers(false, true);
        var yes = new Answers(true, true);

        Assert.Same(FetchResult.Declined, await fetcher.InstallAsync(Item(9, 1), Path.Combine(temp.Path, "v1"), mods, no));
        Assert.False(Directory.Exists(Path.Combine(mods, "Code")));

        await fetcher.InstallAsync(Item(9, 1), Path.Combine(temp.Path, "v1"), mods, yes);
        await fetcher.InstallAsync(Item(9, 2), Path.Combine(temp.Path, "v1"), mods, yes);
        Assert.Equal(1, yes.CodeAsked);
        Assert.True(fetcher.Library.Mods[0].RunsCode);
    }

    [Fact]
    public async Task A_renamed_mod_file_moves_the_folder()
    {
        using var temp = new TempFolder();
        var fetcher = NewFetcher(temp);
        string mods = Path.Combine(temp.Path, "mods");
        temp.Write("v1/Old.mod");
        temp.Write("v2/New.mod");
        var answers = new Answers(true, true);

        await fetcher.InstallAsync(Item(3, 1), Path.Combine(temp.Path, "v1"), mods, answers);
        await fetcher.InstallAsync(Item(3, 2), Path.Combine(temp.Path, "v2"), mods, answers);

        Assert.Equal(["New"], Directory.GetDirectories(mods).Select(Path.GetFileName));
        Assert.Equal("New", fetcher.Library.Mods[0].ModName);
    }

    [Fact]
    public async Task A_mod_file_renamed_only_in_case_keeps_its_folder()
    {
        using var temp = new TempFolder();
        var fetcher = NewFetcher(temp);
        string mods = Path.Combine(temp.Path, "mods");
        temp.Write("v1/races.mod", "1");
        temp.Write("v2/Races.mod", "2");
        var answers = new Answers(true, true);

        await fetcher.InstallAsync(Item(3, 1), Path.Combine(temp.Path, "v1"), mods, answers);
        await fetcher.InstallAsync(Item(3, 2), Path.Combine(temp.Path, "v2"), mods, answers);

        Assert.Equal(0, answers.ReplaceAsked);
        Assert.Equal(["Races"], Directory.GetDirectories(mods).Select(Path.GetFileName));
        Assert.Equal("2", File.ReadAllText(Path.Combine(mods, "Races", "Races.mod")));
    }

    [Fact]
    public async Task Never_deletes_a_folder_another_item_now_holds()
    {
        using var temp = new TempFolder();
        var fetcher = NewFetcher(temp);
        string mods = Path.Combine(temp.Path, "mods");
        temp.Write("a1/Races.mod", "a");
        temp.Write("b/Races.mod", "b");
        temp.Write("a2/Renamed.mod", "a2");
        var answers = new Answers(true, true);

        await fetcher.InstallAsync(Item(1, 1), Path.Combine(temp.Path, "a1"), mods, answers);
        await fetcher.InstallAsync(Item(2, 1), Path.Combine(temp.Path, "b"), mods, answers);
        await fetcher.InstallAsync(Item(1, 2), Path.Combine(temp.Path, "a2"), mods, answers);

        Assert.Equal("b", File.ReadAllText(Path.Combine(mods, "Races", "Races.mod")));
    }

    [Fact]
    public async Task Removing_an_item_keeps_a_folder_another_item_now_holds()
    {
        using var temp = new TempFolder();
        var fetcher = NewFetcher(temp);
        string mods = Path.Combine(temp.Path, "mods");
        temp.Write("a/Races.mod", "a");
        temp.Write("b/Races.mod", "b");
        var answers = new Answers(true, true);

        await fetcher.InstallAsync(Item(1, 1), Path.Combine(temp.Path, "a"), mods, answers);
        await fetcher.InstallAsync(Item(2, 1), Path.Combine(temp.Path, "b"), mods, answers);
        fetcher.Remove(fetcher.Library.Find(1)!, mods, deleteFolder: true);

        Assert.Equal("b", File.ReadAllText(Path.Combine(mods, "Races", "Races.mod")));
        Assert.Equal(2ul, Assert.Single(fetcher.Library.Mods).Id);
    }
}
