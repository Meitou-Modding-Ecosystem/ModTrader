namespace ModTrader.Tests;

public class ModInstallerTests
{
    [Fact]
    public void Names_the_mod_after_its_first_mod_file()
    {
        using var temp = new TempFolder();
        temp.Write("item/Zeta.mod");
        temp.Write("item/KenshiRaces.mod");
        temp.Write("item/sub/Other.mod");

        Assert.Equal("KenshiRaces", ModInstaller.ModName(Path.Combine(temp.Path, "item")));
    }

    [Fact]
    public void An_item_without_a_mod_file_has_no_name()
    {
        using var temp = new TempFolder();
        temp.Write("item/readme.txt");

        Assert.Null(ModInstaller.ModName(Path.Combine(temp.Path, "item")));
    }

    [Theory]
    [InlineData("", false)]
    [InlineData(" Races", false)]
    [InlineData(".hidden", false)]
    [InlineData("..", false)]
    [InlineData("a/b", false)]
    [InlineData("a\\b", false)]
    [InlineData("C:", false)]
    [InlineData("Kenshi Races", true)]
    [InlineData("UWE 2.0", true)]
    public void Only_plain_names_become_folders(string name, bool safe) => Assert.Equal(safe, ModInstaller.IsSafeName(name));

    [Fact]
    public void Installs_as_mods_name_and_replaces_the_old_version_whole()
    {
        using var temp = new TempFolder();
        string mods = Path.Combine(temp.Path, "mods");
        temp.Write("v1/Races.mod", "1");
        temp.Write("v1/old.txt");
        temp.Write("v2/Races.mod", "2");
        temp.Write("v2/items/new.txt");

        ModInstaller.Install(Path.Combine(temp.Path, "v1"), mods, "Races");
        ModInstaller.Install(Path.Combine(temp.Path, "v2"), mods, "Races");

        string target = Path.Combine(mods, "Races");
        Assert.Equal("2", File.ReadAllText(Path.Combine(target, "Races.mod")));
        Assert.True(File.Exists(Path.Combine(target, "items", "new.txt")));
        Assert.False(File.Exists(Path.Combine(target, "old.txt")));
        Assert.Equal(["Races"], Directory.GetDirectories(mods).Select(Path.GetFileName));
    }

    [Fact]
    public void A_failed_copy_keeps_the_old_version()
    {
        using var temp = new TempFolder();
        string mods = Path.Combine(temp.Path, "mods");
        temp.Write("v1/Races.mod", "1");
        ModInstaller.Install(Path.Combine(temp.Path, "v1"), mods, "Races");

        Assert.ThrowsAny<IOException>(() => ModInstaller.Install(Path.Combine(temp.Path, "missing"), mods, "Races"));

        Assert.Equal("1", File.ReadAllText(Path.Combine(mods, "Races", "Races.mod")));
        Assert.Equal(["Races"], Directory.GetDirectories(mods).Select(Path.GetFileName));
    }

    [Fact]
    public void Refuses_an_unsafe_name()
    {
        using var temp = new TempFolder();
        temp.Write("v1/x.mod");

        Assert.Throws<ArgumentException>(() => ModInstaller.Install(Path.Combine(temp.Path, "v1"), Path.Combine(temp.Path, "mods"), ".."));
    }

    [Fact]
    public void Spots_code()
    {
        using var temp = new TempFolder();
        temp.Write("data/Plain.mod");
        temp.Write("code/Code.mod");
        temp.Write("code/meitou.json", "{}");
        temp.Write("dll/Dll.mod");
        temp.Write("dll/plugins/x.dll");

        Assert.False(ModInstaller.RunsCode(Path.Combine(temp.Path, "data")));
        Assert.True(ModInstaller.RunsCode(Path.Combine(temp.Path, "code")));
        Assert.True(ModInstaller.RunsCode(Path.Combine(temp.Path, "dll")));
    }
}
