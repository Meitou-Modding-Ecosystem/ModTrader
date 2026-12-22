namespace ModTrader.Tests;

public class KenshiFolderTests
{
    [Fact]
    public void Reads_library_paths_from_libraryfolders_vdf()
    {
        const string vdf = """
            "libraryfolders"
            {
                "0"
                {
                    "path"		"C:\\Program Files (x86)\\Steam"
                    "label"		""
                }
                "1"
                {
                    "path"		"D:\\SteamLibrary"
                }
            }
            """;

        Assert.Equal([@"C:\Program Files (x86)\Steam", @"D:\SteamLibrary"], KenshiFolder.LibraryPaths(vdf));
    }

    [Fact]
    public void Reads_the_folder_chosen_in_meitous_launcher()
    {
        using var temp = new TempFolder();
        string file = Path.Combine(temp.Path, "launcher.json");

        File.WriteAllText(file, """{ "KenshiPath": "E:\\Games\\Kenshi", "LaunchAsSteamKenshi": true }""");
        Assert.Equal(@"E:\Games\Kenshi", KenshiFolder.MeitouLauncherChoice(file));

        File.WriteAllText(file, """{ "KenshiPath": null }""");
        Assert.Null(KenshiFolder.MeitouLauncherChoice(file));

        File.WriteAllText(file, "not json");
        Assert.Null(KenshiFolder.MeitouLauncherChoice(file));
        Assert.Null(KenshiFolder.MeitouLauncherChoice(Path.Combine(temp.Path, "missing.json")));
    }

    [Fact]
    public void A_kenshi_folder_holds_gamedata_base()
    {
        using var temp = new TempFolder();
        Assert.False(KenshiFolder.IsValid(temp.Path));

        Directory.CreateDirectory(Path.Combine(temp.Path, "data"));
        File.WriteAllText(Path.Combine(temp.Path, "data", "gamedata.base"), "");
        Assert.True(KenshiFolder.IsValid(temp.Path));
    }
}
