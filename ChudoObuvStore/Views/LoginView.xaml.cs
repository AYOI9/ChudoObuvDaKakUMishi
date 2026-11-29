using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ChudoObuvStore.Infrastructure;

namespace ChudoObuvStore.Views
{
    public partial class LoginView : UserControl
    {
        public LoginView()
        {
            InitializeComponent();
            DataObject.AddPastingHandler(LoginTextBox, LoginTextBox_Pasting);
            Loaded += LoginView_Loaded;
        }

        private void LoginView_Loaded(object sender, RoutedEventArgs e)
        {
            LoginTextBox.Focus();
        }

        private void LoginTextBox_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            if (!e.DataObject.GetDataPresent(DataFormats.UnicodeText))
            {
                e.CancelCommand();
                return;
            }

            string? pastedText = e.DataObject.GetData(DataFormats.UnicodeText) as string;
            if (string.IsNullOrEmpty(pastedText))
            {
                return;
            }

            foreach (char symbol in pastedText)
            {
                bool isValidChar = char.IsLetterOrDigit(symbol) || symbol == '_' || symbol == '-' || symbol == '.';
                if (!isValidChar)
                {
                    e.CancelCommand();
                    DialogManager.ShowWarning(
                        "Вставляемый логин содержит недопустимые символы или пробелы.",
                        "Некорректный ввод");
                    return;
                }
            }
        }

        private void LoginTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            foreach (char symbol in e.Text)
            {
                bool isValidChar = char.IsLetterOrDigit(symbol) || symbol == '_' || symbol == '-' || symbol == '.';
                if (!isValidChar)
                {
                    e.Handled = true;
                    DialogManager.ShowWarning(
                        "Логин может содержать только буквы, цифры и символы '_', '-', '.'.\nУдалите недопустимые символы.",
                        "Некорректный ввод");
                    return;
                }
            }
        }

        private void LoginTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Space)
            {
                e.Handled = true;
                DialogManager.ShowWarning(
                    "В логине не допускаются пробелы.",
                    "Некорректный ввод");
            }
        }
    }
}
