using System.Windows;
using ChudoObuvStore.ViewModels;

namespace ChudoObuvStore.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainWindowViewModel();
        }
    }
}
