using System.Windows;
using System.Windows.Media;

namespace ChudoObuvStore.Views
{
    public enum DialogMessageKind
    {
        Information,
        Warning,
        Error,
        Confirmation
    }

    public partial class MessageDialogWindow : Window
    {
        public MessageDialogWindow(string title, string message, DialogMessageKind kind)
        {
            InitializeComponent();
            Title = $"Чудо Обувь — {title}";
            HeaderTitleText.Text = title;
            MessageBodyText.Text = message;
            ApplyKindStyle(kind);
        }

        private void ApplyKindStyle(DialogMessageKind kind)
        {
            if (kind == DialogMessageKind.Error)
            {
                IconSymbolText.Text = "!";
                IconBadgeBorder.Background = new SolidColorBrush(Color.FromRgb(217, 75, 75));
                return;
            }

            if (kind == DialogMessageKind.Warning)
            {
                IconSymbolText.Text = "!";
                IconBadgeBorder.Background = new SolidColorBrush(Color.FromRgb(219, 148, 36));
                return;
            }

            if (kind == DialogMessageKind.Confirmation)
            {
                IconSymbolText.Text = "?";
                IconBadgeBorder.Background = new SolidColorBrush(Color.FromRgb(112, 178, 175));
                PrimaryActionButton.Content = "Подтвердить";
                CancelActionButton.Visibility = Visibility.Visible;
                return;
            }

            IconSymbolText.Text = "i";
            IconBadgeBorder.Background = new SolidColorBrush(Color.FromRgb(112, 178, 175));
        }

        private void PrimaryActionButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void CancelActionButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
