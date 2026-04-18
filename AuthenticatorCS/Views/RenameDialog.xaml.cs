using System.Windows;

namespace Authenticator.Views;

public partial class RenameDialog : Window
{
    internal string NewName => TbName.Text.Trim();

    internal RenameDialog(string current)
    {
        InitializeComponent();
        TbName.Text = current;
        TbName.SelectAll();
        TbName.Focus();
    }

    private void Rename_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TbName.Text))
        { TbError.Text = "Name cannot be empty."; return; }
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
        => DialogResult = false;
}
