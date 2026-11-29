using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ChudoObuvStore.Infrastructure;

namespace ChudoObuvStore.Views
{
    public partial class ProductOrderView : UserControl
    {
        public ProductOrderView()
        {
            InitializeComponent();
            DataObject.AddPastingHandler(QuantityTextBox, QuantityTextBox_Pasting);
        }

        private void QuantityTextBox_Pasting(object sender, DataObjectPastingEventArgs e)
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
                if (!char.IsDigit(symbol))
                {
                    e.CancelCommand();
                    DialogManager.ShowWarning(
                        "В поле количества разрешено вставлять только целые положительные числа.",
                        "Некорректный ввод");
                    return;
                }
            }
        }

        private void QuantityTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            foreach (char symbol in e.Text)
            {
                if (!char.IsDigit(symbol))
                {
                    e.Handled = true;
                    DialogManager.ShowWarning(
                        "В поле количества разрешено вводить только целые положительные цифры.",
                        "Некорректный ввод");
                    return;
                }
            }
        }

        private void QuantityTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Space)
            {
                e.Handled = true;
                DialogManager.ShowWarning(
                    "В поле количества не допускаются пробелы.",
                    "Некорректный ввод");
            }
        }
    }
}
