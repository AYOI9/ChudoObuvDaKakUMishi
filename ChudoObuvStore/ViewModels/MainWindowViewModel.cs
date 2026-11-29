using System.Collections.ObjectModel;
using ChudoObuvStore.Infrastructure;
using ChudoObuvStore.Models;

namespace ChudoObuvStore.ViewModels
{
    public class MainWindowViewModel : BaseViewModel
    {
        private readonly OrderRepository repository;
        private readonly Stack<BaseViewModel> navigationHistory = new Stack<BaseViewModel>();
        private BaseViewModel? currentViewModel;
        private UserAccountModel? currentUser;
        private UserAccountModel? targetOrderCustomer;
        private bool isManagerOrderCreation;

        public MainWindowViewModel()
        {
            repository = new OrderRepository();
            DraftPositions = new ObservableCollection<OrderDraftPosition>();
            DraftPositions.CollectionChanged += (_, _) => NotifyDraftStateChanged();

            GoBackCommand = new RelayCommand(ExecuteGoBack, CanExecuteGoBack);
            OpenCatalogCommand = new RelayCommand(ExecuteOpenCatalog);
            OpenLoginCommand = new RelayCommand(ExecuteOpenLogin);
            LogoutCommand = new RelayCommand(ExecuteLogout);
            OpenOrdersCommand = new RelayCommand(ExecuteOpenOrders);
            OpenDraftOrderCommand = new RelayCommand(ExecuteOpenDraftOrder);

            NavigateToCatalog(clearHistory: true);
        }

        public ObservableCollection<OrderDraftPosition> DraftPositions { get; }

        public RelayCommand GoBackCommand { get; }
        public RelayCommand OpenCatalogCommand { get; }
        public RelayCommand OpenLoginCommand { get; }
        public RelayCommand LogoutCommand { get; }
        public RelayCommand OpenOrdersCommand { get; }
        public RelayCommand OpenDraftOrderCommand { get; }

        public BaseViewModel? CurrentViewModel
        {
            get
            {
                return currentViewModel;
            }
            private set
            {
                if (SetProperty(ref currentViewModel, value))
                {
                    OnPropertyChanged(nameof(WindowTitle));
                    OnPropertyChanged(nameof(PageSubtitle));
                    OnPropertyChanged(nameof(CanGoBack));
                    OnPropertyChanged(nameof(ShowLoginButton));
                    OnPropertyChanged(nameof(ShowLogoutButton));
                }
            }
        }

        public UserAccountModel? CurrentUser
        {
            get
            {
                return currentUser;
            }
            private set
            {
                if (SetProperty(ref currentUser, value))
                {
                    OnPropertyChanged(nameof(UserFullName));
                    OnPropertyChanged(nameof(UserRoleName));
                    OnPropertyChanged(nameof(IsAuthenticated));
                    OnPropertyChanged(nameof(CanManageOrders));
                    OnPropertyChanged(nameof(ShowLoginButton));
                    OnPropertyChanged(nameof(ShowLogoutButton));
                    NotifyDraftStateChanged();
                }
            }
        }

        public UserAccountModel? TargetOrderCustomer
        {
            get
            {
                return targetOrderCustomer;
            }
            set
            {
                SetProperty(ref targetOrderCustomer, value);
            }
        }

        public bool IsManagerOrderCreation
        {
            get
            {
                return isManagerOrderCreation;
            }
            set
            {
                SetProperty(ref isManagerOrderCreation, value);
            }
        }

        public string PageSubtitle
        {
            get
            {
                if (CurrentViewModel != null)
                {
                    return CurrentViewModel.PageTitle;
                }

                return "Каталог товаров";
            }
        }

        public string WindowTitle
        {
            get
            {
                return $"Чудо Обувь — {PageSubtitle}";
            }
        }

        public string UserFullName
        {
            get
            {
                if (CurrentUser == null)
                {
                    return "Гость";
                }

                return CurrentUser.FullName;
            }
        }

        public string UserRoleName
        {
            get
            {
                if (CurrentUser == null)
                {
                    return "Неавторизованный пользователь";
                }

                return CurrentUser.RoleName;
            }
        }

        public bool IsAuthenticated
        {
            get
            {
                return CurrentUser != null;
            }
        }

        public bool CanManageOrders
        {
            get
            {
                return CurrentUser != null && CurrentUser.IsManagerOrAdmin;
            }
        }

        public bool ShowLoginButton
        {
            get
            {
                bool isGuest = CurrentUser == null;
                bool isLoginScreen = CurrentViewModel is LoginViewModel;
                return isGuest && !isLoginScreen;
            }
        }

        public bool ShowLogoutButton
        {
            get
            {
                return CurrentUser != null;
            }
        }

        public bool CanGoBack
        {
            get
            {
                return CanExecuteGoBack();
            }
        }

        public bool HasDraftItems
        {
            get
            {
                return CurrentUser != null && DraftPositions.Count > 0;
            }
        }

        public string DraftButtonText
        {
            get
            {
                return $"Текущий заказ ({DraftPositions.Count})";
            }
        }

        public void NotifyDraftStateChanged()
        {
            OnPropertyChanged(nameof(HasDraftItems));
            OnPropertyChanged(nameof(DraftButtonText));
        }

        public void ClearDraft()
        {
            DraftPositions.Clear();
            TargetOrderCustomer = null;
            IsManagerOrderCreation = false;
            NotifyDraftStateChanged();
        }

        public void SignIn(UserAccountModel user)
        {
            ClearDraft();
            CurrentUser = user;
            NavigateToCatalog(clearHistory: true);
        }

        public void NavigateToCatalog(bool clearHistory = false)
        {
            if (clearHistory)
            {
                navigationHistory.Clear();
            }
            else if (CurrentViewModel != null && !(CurrentViewModel is CatalogViewModel))
            {
                navigationHistory.Push(CurrentViewModel);
            }

            CatalogViewModel catalogVm = new CatalogViewModel(this, repository);
            CurrentViewModel = catalogVm;
        }

        public void NavigateToProductOrder(int productId)
        {
            if (CurrentViewModel != null)
            {
                navigationHistory.Push(CurrentViewModel);
            }

            ProductOrderViewModel productOrderVm = new ProductOrderViewModel(this, repository, productId);
            CurrentViewModel = productOrderVm;
        }

        public void NavigateToOrders()
        {
            if (CurrentUser == null || !CurrentUser.IsManagerOrAdmin)
            {
                DialogManager.ShowError(
                    "Раздел управления заказами доступен только Менеджеру и Администратору.",
                    "Доступ запрещён");
                return;
            }

            if (CurrentViewModel is OrdersManagementViewModel existingOrdersVm)
            {
                existingOrdersVm.ReloadAll();
                return;
            }

            if (CurrentViewModel != null)
            {
                navigationHistory.Push(CurrentViewModel);
            }

            OrdersManagementViewModel ordersVm = new OrdersManagementViewModel(this, repository);
            CurrentViewModel = ordersVm;
        }

        public void StartManagerOrderCreation(UserAccountModel selectedCustomer)
        {
            ClearDraft();
            TargetOrderCustomer = selectedCustomer;
            IsManagerOrderCreation = true;
            NavigateToCatalog(clearHistory: false);
        }

        private bool CanExecuteGoBack()
        {
            return navigationHistory.Count > 0 && !(CurrentViewModel is CatalogViewModel && navigationHistory.Count == 0);
        }

        private void ExecuteGoBack()
        {
            if (navigationHistory.Count == 0)
            {
                return;
            }

            BaseViewModel previousVm = navigationHistory.Pop();
            if (previousVm is CatalogViewModel)
            {
                CatalogViewModel refreshedCatalog = new CatalogViewModel(this, repository);
                CurrentViewModel = refreshedCatalog;
                return;
            }

            if (previousVm is OrdersManagementViewModel)
            {
                OrdersManagementViewModel refreshedOrders = new OrdersManagementViewModel(this, repository);
                CurrentViewModel = refreshedOrders;
                return;
            }

            CurrentViewModel = previousVm;
        }

        private void ExecuteOpenCatalog()
        {
            if (CurrentViewModel is CatalogViewModel)
            {
                return;
            }

            NavigateToCatalog(clearHistory: false);
        }

        private void ExecuteOpenLogin()
        {
            if (CurrentViewModel is LoginViewModel)
            {
                return;
            }

            if (CurrentViewModel != null)
            {
                navigationHistory.Push(CurrentViewModel);
            }

            CurrentViewModel = new LoginViewModel(this, repository);
        }

        private void ExecuteLogout()
        {
            if (DraftPositions.Count > 0)
            {
                bool confirmed = DialogManager.ConfirmAction(
                    "В текущем заказе есть неоформленные позиции. При выходе черновик заказа будет очищен. Выйти?",
                    "Выход из системы");
                if (!confirmed)
                {
                    return;
                }
            }

            ClearDraft();
            CurrentUser = null;
            NavigateToCatalog(clearHistory: true);
        }

        private void ExecuteOpenOrders()
        {
            NavigateToOrders();
        }

        private void ExecuteOpenDraftOrder()
        {
            if (DraftPositions.Count == 0)
            {
                return;
            }

            int firstProductId = DraftPositions[0].ProductId;
            NavigateToProductOrder(firstProductId);
        }
    }
}
