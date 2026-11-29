using ChudoObuvStore.Infrastructure;
using ChudoObuvStore.Models;

namespace ChudoObuvStore.ViewModels
{
    public class LoginViewModel : BaseViewModel
    {
        private readonly MainWindowViewModel shellViewModel;
        private readonly OrderRepository repository;
        private string loginInput = string.Empty;

        public LoginViewModel(MainWindowViewModel shellViewModel, OrderRepository repository)
        {
            this.shellViewModel = shellViewModel;
            this.repository = repository;
            SignInCommand = new RelayCommand(ExecuteSignIn);
            ContinueAsGuestCommand = new RelayCommand(ExecuteContinueAsGuest);
        }

        public override string PageTitle
        {
            get
            {
                return "Авторизация";
            }
        }

        public string LoginInput
        {
            get
            {
                return loginInput;
            }
            set
            {
                SetProperty(ref loginInput, value);
            }
        }

        public RelayCommand SignInCommand { get; }
        public RelayCommand ContinueAsGuestCommand { get; }

        private void ExecuteSignIn()
        {
            string trimmedLogin = LoginInput.Trim();
            if (string.IsNullOrWhiteSpace(trimmedLogin))
            {
                DialogManager.ShowWarning(
                    "Поле логина не заполнено.\nВведите логин пользователя и нажмите «Войти».",
                    "Пустой логин");
                return;
            }

            try
            {
                UserAccountModel? user = repository.FindUserByLogin(trimmedLogin);
                if (user == null)
                {
                    DialogManager.ShowError(
                        $"Пользователь с логином «{trimmedLogin}» не найден в базе данных.\nПроверьте логин (например: isivanov, papetrov, asidorova) и попробуйте снова.",
                        "Ошибка авторизации");
                    return;
                }

                shellViewModel.SignIn(user);
            }
            catch (Exception ex)
            {
                DialogManager.ShowError(
                    $"Не удалось выполнить вход из-за ошибки базы данных:\n{ex.Message}",
                    "Ошибка подключения");
            }
        }

        private void ExecuteContinueAsGuest()
        {
            shellViewModel.ClearDraft();
            shellViewModel.NavigateToCatalog(clearHistory: true);
        }
    }
}
