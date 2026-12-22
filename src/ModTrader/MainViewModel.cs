using System.Collections.ObjectModel;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ModTrader.App;

/// <summary>
/// The window's state: the Kenshi folder, the fetched mods and what is running.
/// </summary>
public partial class MainViewModel : ObservableObject, IFetchQuestions
{
    #region State

    readonly HttpClient _http;
    readonly SteamCmd _steamCmd;
    readonly Fetcher _fetcher;
    readonly IDialogs _dialogs;

    /// <summary>
    /// The fetched mods.
    /// </summary>
    public ObservableCollection<ModRowViewModel> Mods { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ModsFolder), nameof(KenshiText), nameof(HasKenshi))]
    private string? _kenshiPath;

    [ObservableProperty]
    private string _linkText = "";

    [ObservableProperty]
    private string _status = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Idle))]
    [NotifyCanExecuteChangedFor(nameof(AddCommand), nameof(CheckCommand), nameof(UpdateAllCommand), nameof(ChooseKenshiCommand))]
    private bool _busy;

    /// <summary>
    /// The mods folder Meitou loads from.
    /// </summary>
    public string? ModsFolder => HasKenshi ? KenshiFolder.ModsFolder(KenshiPath!) : null;

    /// <summary>
    /// Whether a Kenshi folder is set.
    /// </summary>
    public bool HasKenshi => KenshiFolder.IsValid(KenshiPath);

    /// <summary>
    /// The Kenshi folder line.
    /// </summary>
    public string KenshiText => HasKenshi ? $"Mods go to: {ModsFolder}" : "Kenshi folder not found. Choose it to start.";

    /// <summary>
    /// Nothing is running.
    /// </summary>
    public bool Idle => !Busy;

    /// <summary>
    /// The list is empty.
    /// </summary>
    public bool IsEmpty => Mods.Count == 0;

    public MainViewModel(IDialogs dialogs)
    {
        _dialogs = dialogs;
        _http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("ModTrader/" + typeof(MainViewModel).Assembly.GetName().Version?.ToString(3));
        _steamCmd = new SteamCmd(AppFolders.SteamCmd, _http);
        var library = Library.Load(AppFolders.LibraryFile);
        _fetcher = new Fetcher(new SteamWorkshopApi(_http), _steamCmd, library, AppFolders.LibraryFile);

        KenshiPath = KenshiFolder.IsValid(library.KenshiPath) ? library.KenshiPath : KenshiFolder.Find();
        foreach (var entry in library.Mods) Mods.Add(NewRow(entry));
        Mods.CollectionChanged += (_, _) => OnPropertyChanged(nameof(IsEmpty));
        RefreshStates(null);
    }

    #endregion

    #region Commands

    /// <summary>
    /// Checks the Workshop for updates when the window opens.
    /// </summary>
    public Task StartAsync() => Mods.Count > 0 ? CheckAsync() : Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(Idle))]
    private async Task AddAsync()
    {
        var ids = WorkshopLink.ParseMany(LinkText);
        if (ids.Count == 0)
        {
            Status = "Paste a Workshop page link (steamcommunity.com/sharedfiles/filedetails/?id=...) or an item id.";
            return;
        }

        foreach (ulong id in ids)
            if (!await FetchAsync(id, Mods.FirstOrDefault(m => m.Entry.Id == id))) break;
        LinkText = "";
    }

    [RelayCommand(CanExecute = nameof(Idle))]
    private async Task CheckAsync()
    {
        await RunAsync("Checking the Workshop for updates...", async () =>
        {
            var latest = await _fetcher.CheckAsync(CancellationToken.None);
            RefreshStates(latest);
            int updates = Mods.Count(m => m.State == ModState.UpdateAvailable);
            Status = updates == 0 ? "Everything is up to date." : $"{updates} update{(updates == 1 ? "" : "s")} available.";
            await LoadPreviewsAsync();
        });
    }

    [RelayCommand(CanExecute = nameof(Idle))]
    private async Task UpdateAllAsync()
    {
        foreach (var row in Mods.Where(m => m.State is ModState.UpdateAvailable or ModState.Missing).ToList())
            if (!await FetchAsync(row.Entry.Id, row)) break;
    }

    [RelayCommand(CanExecute = nameof(Idle))]
    private async Task ChooseKenshiAsync()
    {
        string? picked = await _dialogs.PickFolderAsync("Choose your Kenshi folder (the one with data\\gamedata.base)");
        if (picked is null) return;
        if (!KenshiFolder.IsValid(picked))
        {
            Status = "That is not a Kenshi folder: it has no data\\gamedata.base.";
            return;
        }

        KenshiPath = picked;
        _fetcher.Library.KenshiPath = picked;
        _fetcher.Save();
        RefreshStates(null);
        Status = "Kenshi folder set.";
    }

    [RelayCommand]
    private void OpenModsFolder()
    {
        if (ModsFolder is { } folder && Directory.Exists(folder)) Links.Open(folder);
    }

    [RelayCommand]
    private static void OpenProjectPage() => Links.Open("https://github.com/Meitou-Modding-Ecosystem/ModTrader");

    #endregion

    #region Fetching

    /// <summary>
    /// Fetches one item (new, or an update of <paramref name="row"/>); false when it failed or the player said no, which stops a batch.
    /// </summary>
    public async Task<bool> FetchAsync(ulong id, ModRowViewModel? row)
    {
        if (ModsFolder is not { } mods)
        {
            Status = "Choose your Kenshi folder first.";
            return false;
        }
        if (Busy) return false;

        bool ok = false;
        if (row is not null) row.Working = true;
        await RunAsync($"Fetching {row?.Title ?? $"Workshop item {id}"}...", async () =>
        {
            if (!await EnsureSteamCmdAsync()) return;

            var result = await _fetcher.FetchAsync(id, mods, this, line => Dispatcher.UIThread.Post(() => ShowProgress(line)),
                CancellationToken.None);
            ok = Show(result, row);
        });
        if (row is not null) row.Working = false;
        return ok;
    }

    /// <summary>
    /// Asks once for leave to download SteamCMD from Valve, then downloads it when it is missing.
    /// </summary>
    async Task<bool> EnsureSteamCmdAsync()
    {
        if (!_fetcher.Library.SteamCmdAccepted)
        {
            bool yes = await _dialogs.AskAsync("Download SteamCMD from Valve?",
                "Mod Trader downloads Workshop mods with SteamCMD, Valve's free command-line Steam tool.\n\n"
                + $"It will download SteamCMD from Valve's own server ({SteamCmd.DownloadUrl.Host}) into\n{_steamCmd.Folder}\n\n"
                + "SteamCMD logs in anonymously. You never give Mod Trader or SteamCMD a Steam account or password, and only public "
                + "Workshop items can be downloaded.",
                "Download SteamCMD", "Not now");
            if (!yes) return false;

            _fetcher.Library.SteamCmdAccepted = true;
            _fetcher.Save();
        }
        if (_steamCmd.IsInstalled) return true;

        Status = "Downloading SteamCMD from Valve...";
        await _steamCmd.InstallAsync(CancellationToken.None);
        return true;
    }

    /// <summary>
    /// Puts a fetch's result into the list and the status line; true on success.
    /// </summary>
    bool Show(FetchResult result, ModRowViewModel? row)
    {
        if (result.Problem is { } problem) Status = problem;
        if (result.Entry is not { } entry)
        {
            if (result.Problem is null) Status = "Nothing was changed.";
            return false;
        }

        var shown = row ?? Mods.FirstOrDefault(m => m.Entry == entry);
        if (shown is null)
        {
            shown = NewRow(entry);
            Mods.Add(shown);
        }
        shown.Refresh(new WorkshopItemInfo(entry.Id, true, Kenshi.AppId, entry.Title, entry.Version, entry.PreviewUrl, entry.Size), ModsFolder);
        _ = LoadPreviewAsync(shown);
        Status = $"Installed {entry.Title} into mods\\{entry.ModName}. Enable it in Meitou's launcher.";
        return true;
    }

    /// <summary>
    /// Shows the useful lines of SteamCMD's output as it runs.
    /// </summary>
    void ShowProgress(string line)
    {
        string trimmed = line.Trim();
        if (trimmed.Length == 0 || trimmed.StartsWith("Redirecting", StringComparison.Ordinal)) return;

        Status = trimmed.Length > 140 ? trimmed[..140] + "..." : trimmed;
    }

    /// <inheritdoc />
    public Task<bool> AllowCodeAsync(WorkshopItemInfo item) => _dialogs.AskAsync("This mod runs code",
        $"\"{item.Title}\" contains code (a DLL) that Meitou will run on your computer when the mod is enabled.\n\n"
        + "Only install code mods from authors you trust. Install it?",
        "Install", "Cancel");

    /// <inheritdoc />
    public Task<bool> ReplaceFolderAsync(WorkshopItemInfo item, string modName) => _dialogs.AskAsync("Replace a mod folder?",
        $"Your mods folder already has a \"{modName}\" folder that Mod Trader did not install for this item. "
        + $"Replace it with \"{item.Title}\"?\n\nThe folder's current contents will be deleted.",
        "Replace", "Cancel");

    #endregion

    #region Removing

    /// <summary>
    /// Removes a mod from the list, asking whether to delete its folder too.
    /// </summary>
    public async Task RemoveAsync(ModRowViewModel row)
    {
        if (Busy) return;

        bool delete = await _dialogs.AskAsync("Remove mod",
            $"Remove \"{row.Title}\" from Mod Trader and delete its folder mods\\{row.Entry.ModName}?",
            "Delete it", "Cancel");
        if (!delete) return;

        try
        {
            _fetcher.Remove(row.Entry, ModsFolder, deleteFolder: true);
            Mods.Remove(row);
            Status = $"Removed {row.Title}.";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Status = $"Could not delete the folder: {e.Message} Close the game and try again.";
        }
    }

    #endregion

    #region Helpers

    ModRowViewModel NewRow(LibraryEntry entry) => new(entry, this);

    /// <summary>
    /// Works out every row's state from the Workshop's details (null: keep what each row has).
    /// </summary>
    void RefreshStates(IReadOnlyDictionary<ulong, WorkshopItemInfo>? latest)
    {
        foreach (var row in Mods) row.Refresh(latest is null ? row.Latest : latest.GetValueOrDefault(row.Entry.Id), ModsFolder);
    }

    /// <summary>
    /// Runs <paramref name="work"/> with the window marked busy, turning network and disk failures into the status line.
    /// </summary>
    async Task RunAsync(string message, Func<Task> work)
    {
        Busy = true;
        Status = message;
        try
        {
            await work();
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            Status = $"Steam could not be reached: {e.Message}";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException
            or System.ComponentModel.Win32Exception)
        {
            Status = $"Something went wrong: {e.Message}";
        }
        finally
        {
            Busy = false;
        }
    }

    async Task LoadPreviewsAsync()
    {
        foreach (var row in Mods.Where(m => m.Preview is null)) await LoadPreviewAsync(row);
    }

    /// <summary>
    /// Downloads a row's preview picture, small, from Steam's image server; a failure leaves it blank.
    /// </summary>
    async Task LoadPreviewAsync(ModRowViewModel row)
    {
        string? url = row.Latest?.PreviewUrl ?? row.Entry.PreviewUrl;
        if (url is null || !url.StartsWith("https://", StringComparison.Ordinal)) return;

        try
        {
            string sized = url + (url.Contains('?') ? "&" : "?") + "imw=192&imh=192&ima=fit&impolicy=Letterbox";
            await using var stream = new MemoryStream(await _http.GetByteArrayAsync(sized));
            row.Preview = Bitmap.DecodeToWidth(stream, 192);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or ArgumentException or InvalidOperationException)
        {
            // No picture; the row shows without one.
        }
    }

    #endregion
}
