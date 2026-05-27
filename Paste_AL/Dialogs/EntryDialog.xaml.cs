using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Paste_AL.Dialogs;

public partial class EntryDialog : Window
{
    public string KeyText
    {
        get => KeyBox.Text;
        set => KeyBox.Text = value;
    }

    public string ValueText
    {
        get => ValueBox.Text;
        set => ValueBox.Text = value;
    }

    public EntryDialog()
    {
        InitializeComponent();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        // Focus the Value box so user can paste immediately
        ValueBox.Focus();
        ValueBox.SelectAll();
    }

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        this.DialogResult = true;
        this.Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        this.DialogResult = false;
        this.Close();
    }
}
