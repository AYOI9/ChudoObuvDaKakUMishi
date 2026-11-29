using System.Windows;
using System.Windows.Threading;
using ChudoObuvStore.Infrastructure;

namespace ChudoObuvStore
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            DispatcherUnhandledException += App_DispatcherUnhandledException;
        }

        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            e.Handled = true;
            DialogManager.ShowError(
                $"Произошла непредвиденная ошибка:\n{e.Exception.Message}\n\nПроверьте подключение к базе данных и повторите действие.",
                "Ошибка приложения");
        }
    }
}
