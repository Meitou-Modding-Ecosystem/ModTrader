using Avalonia.Media;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ModTrader.App;

/// <summary>
/// One fetched mod in the list.
/// </summary>
public partial class ModRowViewModel(LibraryEntry entry, MainViewModel owner) : ObservableObject
{
    /// <summary>
    /// The library entry shown.
    /// </summary>
    public LibraryEntry Entry { get; } = entry;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(StateBrush), nameof(CanUpdate), nameof(UpdateLabel))]
    private ModState _state;

    [ObservableProperty]
    private WorkshopItemInfo? _latest;

    [ObservableProperty]
    private Bitmap? _preview;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanUpdate))]
    private bool _working;

    /// <summary>
    /// The title, as the Workshop has it now when checked.
    /// </summary>
    public string Title => Latest?.Found == true ? Latest.Title : Entry.Title;

    /// <summary>
    /// Where it is installed.
    /// </summary>
    public string FolderText => $"mods\\{Entry.ModName}" + (Entry.RunsCode ? "   ·   runs code" : "");

    /// <summary>
    /// The installed and the Workshop's versions.
    /// </summary>
    public string VersionText
    {
        get
        {
            string installed = $"Your version: {Entry.Version.LocalDateTime:d MMM yyyy, HH:mm}";
            return Latest?.Found == true ? installed + $"   ·   Workshop: {Latest.Updated.LocalDateTime:d MMM yyyy, HH:mm}" : installed;
        }
    }

    /// <summary>
    /// The state in words.
    /// </summary>
    public string StateText => State switch
    {
        ModState.UpToDate => "Up to date",
        ModState.UpdateAvailable => "Update available",
        ModState.Missing => "Folder missing",
        ModState.Unavailable => "Gone from the Workshop",
        _ => "Not checked",
    };

    /// <summary>
    /// The state's colour.
    /// </summary>
    public IBrush StateBrush => State switch
    {
        ModState.UpToDate => new SolidColorBrush(Color.Parse("#2E6B3A")),
        ModState.UpdateAvailable => new SolidColorBrush(Color.Parse("#8A5A12")),
        ModState.Missing or ModState.Unavailable => new SolidColorBrush(Color.Parse("#7A2E2E")),
        _ => new SolidColorBrush(Color.Parse("#44474F")),
    };

    /// <summary>
    /// Whether Update can run: the Workshop still has it and nothing else runs.
    /// </summary>
    public bool CanUpdate => !Working && State != ModState.Unavailable;

    /// <summary>
    /// Update when there is one, else a fresh copy.
    /// </summary>
    public string UpdateLabel => State == ModState.Missing ? "Reinstall" : "Update";

    /// <summary>
    /// Takes the Workshop's details and works out the state.
    /// </summary>
    public void Refresh(WorkshopItemInfo? latest, string? modsFolder)
    {
        Latest = latest;
        State = ModStates.Of(Entry, latest, modsFolder);
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(FolderText));
        OnPropertyChanged(nameof(VersionText));
    }

    [RelayCommand]
    private Task UpdateAsync() => owner.FetchAsync(Entry.Id, this);

    [RelayCommand]
    private void OpenPage() => Links.Open(Kenshi.WorkshopPage(Entry.Id).ToString());

    [RelayCommand]
    private Task RemoveAsync() => owner.RemoveAsync(this);
}
