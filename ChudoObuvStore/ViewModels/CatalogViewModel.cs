using System.Collections.ObjectModel;
using System.Globalization;
using ChudoObuvStore.Infrastructure;
using ChudoObuvStore.Models;

namespace ChudoObuvStore.ViewModels
{
    public class CatalogViewModel : BaseViewModel
    {
        private readonly MainWindowViewModel shellViewModel;
        private readonly OrderRepository repository;
        private List<ShoeModel> allShoes = new List<ShoeModel>();
        private string searchText = string.Empty;
        private CategoryModel? selectedCategory;
        private string selectedSortOption = "По умолчанию";
        private string catalogCountText = string.Empty;

        public CatalogViewModel(MainWindowViewModel shellViewModel, OrderRepository repository)
        {
            this.shellViewModel = shellViewModel;
            this.repository = repository;

            FilteredShoes = new ObservableCollection<ShoeModel>();
            Categories = new ObservableCollection<CategoryModel>();
            SortOptions = new List<string>
            {
                "По умолчанию",
                "По возрастанию цены",
                "По убыванию цены"
            };

            OpenProductCommand = new RelayCommand(ExecuteOpenProduct);
            OpenDraftOrderCommand = new RelayCommand(ExecuteOpenDraftOrder);
            CancelDraftOrderCommand = new RelayCommand(ExecuteCancelDraftOrder);
            CancelManagerOrderCommand = new RelayCommand(ExecuteCancelManagerOrder);
            ResetFiltersCommand = new RelayCommand(ExecuteResetFilters);

            LoadInitialData();
        }

        public override string PageTitle
        {
            get
            {
                return "Каталог товаров";
            }
        }

        public ObservableCollection<ShoeModel> FilteredShoes { get; }
        public ObservableCollection<CategoryModel> Categories { get; }
        public List<string> SortOptions { get; }

        public RelayCommand OpenProductCommand { get; }
        public RelayCommand OpenDraftOrderCommand { get; }
        public RelayCommand CancelDraftOrderCommand { get; }
        public RelayCommand CancelManagerOrderCommand { get; }
        public RelayCommand ResetFiltersCommand { get; }

        public bool IsAuthenticated
        {
            get
            {
                return shellViewModel.IsAuthenticated;
            }
        }

        public bool IsGuest
        {
            get
            {
                return !shellViewModel.IsAuthenticated;
            }
        }

        public bool IsManagerOrderBannerVisible
        {
            get
            {
                return shellViewModel.IsManagerOrderCreation && shellViewModel.TargetOrderCustomer != null;
            }
        }

        public string ManagerOrderBannerText
        {
            get
            {
                if (shellViewModel.TargetOrderCustomer == null)
                {
                    return string.Empty;
                }

                return $"Оформление нового заказа для клиента: {shellViewModel.TargetOrderCustomer.FullName}. Выберите модель обуви из каталога.";
            }
        }

        public bool IsDraftBannerVisible
        {
            get
            {
                return shellViewModel.HasDraftItems;
            }
        }

        public string DraftSummaryText
        {
            get
            {
                int totalPairs = 0;
                decimal totalSum = 0m;
                foreach (OrderDraftPosition item in shellViewModel.DraftPositions)
                {
                    totalPairs += item.Quantity;
                    totalSum += item.LineTotal;
                }

                CultureInfo ruCulture = new CultureInfo("ru-RU");
                string formattedSum = totalSum.ToString("N2", ruCulture);
                return $"Текущий заказ: позиций {shellViewModel.DraftPositions.Count}, пар {totalPairs} на сумму {formattedSum} ₽";
            }
        }

        public string SearchText
        {
            get
            {
                return searchText;
            }
            set
            {
                if (SetProperty(ref searchText, value))
                {
                    ApplyFiltersAndSorting();
                }
            }
        }

        public CategoryModel? SelectedCategory
        {
            get
            {
                return selectedCategory;
            }
            set
            {
                if (SetProperty(ref selectedCategory, value))
                {
                    ApplyFiltersAndSorting();
                }
            }
        }

        public string SelectedSortOption
        {
            get
            {
                return selectedSortOption;
            }
            set
            {
                if (SetProperty(ref selectedSortOption, value))
                {
                    ApplyFiltersAndSorting();
                }
            }
        }

        public string CatalogCountText
        {
            get
            {
                return catalogCountText;
            }
            private set
            {
                SetProperty(ref catalogCountText, value);
            }
        }

        private void LoadInitialData()
        {
            try
            {
                allShoes = repository.LoadCatalogShoes(DateTime.Today);
                List<CategoryModel> loadedCategories = repository.LoadCategories();

                Categories.Clear();
                foreach (CategoryModel category in loadedCategories)
                {
                    Categories.Add(category);
                }

                selectedCategory = Categories.FirstOrDefault();
                OnPropertyChanged(nameof(SelectedCategory));
                ApplyFiltersAndSorting();
            }
            catch (Exception ex)
            {
                DialogManager.ShowError(
                    $"Не удалось загрузить каталог товаров из базы данных:\n{ex.Message}",
                    "Ошибка загрузки каталога");
            }
        }

        private void ApplyFiltersAndSorting()
        {
            IEnumerable<ShoeModel> query = allShoes;

            if (IsAuthenticated)
            {
                string trimmedSearch = SearchText.Trim();
                if (!string.IsNullOrWhiteSpace(trimmedSearch))
                {
                    query = query.Where(shoe =>
                        shoe.ProductName.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase) ||
                        shoe.Description.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase));
                }

                if (SelectedCategory != null && SelectedCategory.CategoryId > 0)
                {
                    query = query.Where(shoe => shoe.CategoryId == SelectedCategory.CategoryId);
                }

                if (SelectedSortOption == "По возрастанию цены")
                {
                    query = query.OrderBy(shoe => shoe.FinalPrice);
                }
                else if (SelectedSortOption == "По убыванию цены")
                {
                    query = query.OrderByDescending(shoe => shoe.FinalPrice);
                }
            }

            List<ShoeModel> resultList = query.ToList();
            FilteredShoes.Clear();
            foreach (ShoeModel item in resultList)
            {
                FilteredShoes.Add(item);
            }

            CatalogCountText = $"Показано моделей: {resultList.Count} из {allShoes.Count}";
        }

        private void ExecuteOpenProduct(object? parameter)
        {
            if (parameter is not ShoeModel selectedShoe)
            {
                return;
            }

            if (!IsAuthenticated)
            {
                DialogManager.ShowInformation(
                    "Просмотр подробной информации о модели и оформление заказа доступны только авторизованным пользователям.\nНажмите «Войти» в правом верхнем углу.",
                    "Требуется авторизация");
                return;
            }

            shellViewModel.NavigateToProductOrder(selectedShoe.ProductId);
        }

        private void ExecuteOpenDraftOrder()
        {
            if (shellViewModel.DraftPositions.Count == 0)
            {
                return;
            }

            int firstProductId = shellViewModel.DraftPositions[0].ProductId;
            shellViewModel.NavigateToProductOrder(firstProductId);
        }

        private void ExecuteCancelDraftOrder()
        {
            bool confirmed = DialogManager.ConfirmAction(
                "Отменить текущий заказ и очистить все добавленные позиции?",
                "Отмена заказа");
            if (!confirmed)
            {
                return;
            }

            shellViewModel.ClearDraft();
            OnPropertyChanged(nameof(IsManagerOrderBannerVisible));
            OnPropertyChanged(nameof(IsDraftBannerVisible));
            OnPropertyChanged(nameof(DraftSummaryText));
        }

        private void ExecuteCancelManagerOrder()
        {
            if (shellViewModel.DraftPositions.Count > 0)
            {
                bool confirmed = DialogManager.ConfirmAction(
                    "В заказе уже есть выбранные позиции. Отменить создание заказа и вернуться к списку заказов?",
                    "Отмена создания заказа");
                if (!confirmed)
                {
                    return;
                }
            }

            shellViewModel.ClearDraft();
            shellViewModel.NavigateToOrders();
        }

        private void ExecuteResetFilters()
        {
            searchText = string.Empty;
            selectedCategory = Categories.FirstOrDefault();
            selectedSortOption = "По умолчанию";
            OnPropertyChanged(nameof(SearchText));
            OnPropertyChanged(nameof(SelectedCategory));
            OnPropertyChanged(nameof(SelectedSortOption));
            ApplyFiltersAndSorting();
        }
    }
}
