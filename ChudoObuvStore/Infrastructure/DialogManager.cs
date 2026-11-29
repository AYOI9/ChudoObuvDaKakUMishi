using System.Windows;
using ChudoObuvStore.Views;

namespace ChudoObuvStore.Infrastructure
{
    public static class DialogManager
    {
        public static void ShowInformation(string message, string title = "Информация")
        {
            ShowDialog(title, message, DialogMessageKind.Information);
        }

        public static void ShowWarning(string message, string title = "Предупреждение")
        {
            ShowDialog(title, message, DialogMessageKind.Warning);
        }

        public static void ShowError(string message, string title = "Ошибка")
        {
            ShowDialog(title, message, DialogMessageKind.Error);
        }

        public static bool ConfirmAction(string message, string title = "Подтверждение действия")
        {
            bool? result = ShowDialog(title, message, DialogMessageKind.Confirmation);
            return result == true;
        }

        private static bool? ShowDialog(string title, string message, DialogMessageKind kind)
        {
            MessageDialogWindow dialogWindow = new MessageDialogWindow(title, message, kind);
            Window? activeOwner = Application.Current?.Windows
                .OfType<Window>()
                .FirstOrDefault(window => window.IsActive);

            if (activeOwner != null && activeOwner != dialogWindow)
            {
                dialogWindow.Owner = activeOwner;
            }
            else if (Application.Current?.MainWindow != null && Application.Current.MainWindow.IsLoaded)
            {
                dialogWindow.Owner = Application.Current.MainWindow;
            }

            return dialogWindow.ShowDialog();
        }
    }
}
