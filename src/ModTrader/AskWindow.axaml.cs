using Avalonia.Controls;

namespace ModTrader.App;

/// <summary>
/// A yes/no question; closes with true for yes.
/// </summary>
public partial class AskWindow : Window
{
    /// <summary>
    /// For the designer.
    /// </summary>
    public AskWindow() => InitializeComponent();

    public AskWindow(string title, string message, string yes, string no)
    {
        InitializeComponent();
        Title = title;
        Message.Text = message;
        Yes.Content = yes;
        No.Content = no;
        Yes.Click += (_, _) => Close(true);
        No.Click += (_, _) => Close(false);
    }
}
