using System.Windows;
using System.Windows.Media;

namespace DurtyCarsTool.App.Views;

public partial class ConfirmDialog : Window
{
    public ConfirmDialog()
    {
        InitializeComponent();
    }

    public static bool Ask(
        Window? owner,
        string title,
        string message,
        string okText = "Continuar",
        string cancelText = "Cancelar",
        bool showCancel = true)
    {
        var dialog = new ConfirmDialog();
        if (owner is not null && owner.IsVisible)
        {
            dialog.Owner = owner;
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        else
        {
            dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        dialog.TitleText.Text = title;
        dialog.MessageText.Text = message;
        dialog.OkButton.Content = okText;
        dialog.CancelButton.Content = cancelText;
        dialog.CancelButton.Visibility = showCancel ? Visibility.Visible : Visibility.Collapsed;

        if (!showCancel)
        {
            dialog.DialogIcon.Data = (Geometry?)dialog.TryFindResource("IconWarning") ?? dialog.DialogIcon.Data;
        }

        return dialog.ShowDialog() == true;
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
