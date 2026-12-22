using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace ModTrader.App;

/// <summary>
/// The main window; it also answers the view model's questions with dialogs.
/// </summary>
public partial class MainWindow : Window, IDialogs
{
    public MainWindow()
    {
        InitializeComponent();
        var model = new MainViewModel(this);
        DataContext = model;
        Opened += async (_, _) => await model.StartAsync();
    }

    /// <inheritdoc />
    public Task<bool> AskAsync(string title, string message, string yes, string no) =>
        new AskWindow(title, message, yes, no).ShowDialog<bool>(this);

    /// <inheritdoc />
    public async Task<string?> PickFolderAsync(string title)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title, AllowMultiple = false });
        return folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
    }
}
