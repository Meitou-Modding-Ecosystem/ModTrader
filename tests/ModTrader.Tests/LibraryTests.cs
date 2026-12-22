namespace ModTrader.Tests;

public class LibraryTests
{
    [Fact]
    public void Round_trips()
    {
        using var temp = new TempFolder();
        string path = Path.Combine(temp.Path, "sub", "library.json");
        var library = new Library { KenshiPath = @"C:\Kenshi", SteamCmdAccepted = true };
        library.Mods.Add(new LibraryEntry
        {
            Id = 3845645473, Title = "Meitou Races", ModName = "KenshiRaces", Version = DateTimeOffset.FromUnixTimeSeconds(1766400000),
            RunsCode = true, Size = 681863,
        });

        library.Save(path);
        var read = Library.Load(path);

        Assert.Equal(@"C:\Kenshi", read.KenshiPath);
        Assert.True(read.SteamCmdAccepted);
        var entry = Assert.Single(read.Mods);
        Assert.Equal("KenshiRaces", entry.ModName);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1766400000), entry.Version);
        Assert.True(entry.RunsCode);
    }

    [Fact]
    public void An_unreadable_file_is_an_empty_library()
    {
        using var temp = new TempFolder();
        Assert.Empty(Library.Load(temp.Write("library.json", "{ broken")).Mods);
        Assert.Empty(Library.Load(Path.Combine(temp.Path, "missing.json")).Mods);
    }

    [Fact]
    public void States_follow_the_folder_and_the_workshop()
    {
        using var temp = new TempFolder();
        string mods = Path.Combine(temp.Path, "mods");
        var installed = DateTimeOffset.FromUnixTimeSeconds(1000);
        var entry = new LibraryEntry { Id = 1, ModName = "Races", Version = installed };
        WorkshopItemInfo Latest(DateTimeOffset updated, uint app = Kenshi.AppId) => new(1, true, app, "Races", updated, null, 0);

        Assert.Equal(ModState.Missing, ModStates.Of(entry, Latest(installed), mods));

        temp.Write("mods/Races/Races.mod");
        Assert.Equal(ModState.Unchecked, ModStates.Of(entry, null, mods));
        Assert.Equal(ModState.UpToDate, ModStates.Of(entry, Latest(installed), mods));
        Assert.Equal(ModState.UpdateAvailable, ModStates.Of(entry, Latest(installed.AddSeconds(1)), mods));
        Assert.Equal(ModState.Unavailable, ModStates.Of(entry, new WorkshopItemInfo(1, false, 0, "", default, null, 0), mods));
        Assert.Equal(ModState.Unavailable, ModStates.Of(entry, Latest(installed, 294100), mods));
    }
}
