using System.Collections.ObjectModel;
using System.Globalization;
using ChudoObuvStore.Infrastructure;
using ChudoObuvStore.Models;

namespace ChudoObuvStore.ViewModels
{
    public class ProductOrderViewModel : BaseViewModel
    {
        private readonly MainWindowViewModel shellViewModel;
        private readonly OrderRepository repository;
        private readonly int productId;

        private ShoeModel? shoe;
        private SizeAvailability? selectedSize;
        private UserAccountModel? selectedCustomer;
        private string sizeRangeSummary = string.Empty;
        private string quantityInput = "1";
        private string availabilityHint = string.Empty;
        private bool hasAvailableSizes;

        public ProductOrderViewModel(MainWindowViewModel shellViewModel, OrderRepository repository, int productId)
        {
            this.shellViewModel = shellViewModel;
            this.repository = repository;
            this.productId = productId;

            AvailableSizes = new ObservableCollection<SizeAvailability>();
            Customers = new ObservableCollection<UserAccountModel>();
            DraftPositions = shellViewModel.DraftPositions;
            DraftPositions.CollectionChanged += (_, _) => OnDraftChanged();

            DecreaseQuantityCommand = new RelayCommand(ExecuteDecreaseQuantity);
            IncreaseQuantityCommand = new RelayCommand(ExecuteIncreaseQuantity);
            AddPositionCommand = new RelayCommand(ExecuteAddPosition, () => HasAvailableSizes);
            RemoveDraftPositionCommand = new RelayCommand(ExecuteRemoveDraftPosition);
            ConfirmOrderCommand = new RelayCommand(ExecuteConfirmOrder, () => DraftPositions.Count > 0);
            BackToCatalogCommand = new RelayCommand(ExecuteBackToCatalog);
            CancelOrderCommand = new RelayCommand(ExecuteCancelOrder);

            LoadProductData();
            LoadCustomers();
        }

        public override string PageTitle
        {
            get
            {
                return "Карточка товара и оформление заказа";
            }
        }

        public ObservableCollection<SizeAvailability> AvailableSizes { get; }
        public ObservableCollection<UserAccountModel> Customers { get; }
        public ObservableCollection<OrderDraftPosition> DraftPositions { get; }

        public RelayCommand DecreaseQuantityCommand { get; }
        public RelayCommand IncreaseQuantityCommand { get; }
        public RelayCommand AddPositionCommand { get; }
        public RelayCommand RemoveDraftPositionCommand { get; }
        public RelayCommand ConfirmOrderCommand { get; }
        public RelayCommand BackToCatalogCommand { get; }
        public RelayCommand CancelOrderCommand { get; }

        public ShoeModel? Shoe
        {
            get
            {
                return shoe;
            }
            private set
            {
                SetProperty(ref shoe, value);
            }
        }

        public string SizeRangeSummary
        {
            get
            {
                return sizeRangeSummary;
            }
            private set
            {
                SetProperty(ref sizeRangeSummary, value);
            }
        }

        public SizeAvailability? SelectedSize
        {
            get
            {
                return selectedSize;
            }
            set
            {
                if (SetProperty(ref selectedSize, value))
                {
                    UpdateAvailabilityHint();
                }
            }
        }

        public string QuantityInput
        {
            get
            {
                return quantityInput;
            }
            set
            {
                SetProperty(ref quantityInput, value);
            }
        }

        public string AvailabilityHint
        {
            get
            {
                return availabilityHint;
            }
            private set
            {
                SetProperty(ref availabilityHint, value);
            }
        }

        public bool HasAvailableSizes
        {
            get
            {
                return hasAvailableSizes;
            }
            private set
            {
                SetProperty(ref hasAvailableSizes, value);
            }
        }

        public bool IsCustomerSelectorVisible
        {
            get
            {
                return shellViewModel.CurrentUser != null && shellViewModel.CurrentUser.IsManagerOrAdmin;
            }
        }

        public UserAccountModel? SelectedCustomer
        {
            get
            {
                return selectedCustomer;
            }
            set
            {
                if (SetProperty(ref selectedCustomer, value))
                {
                    shellViewModel.TargetOrderCustomer = value;
                }
            }
        }

        public string DraftTotalFormatted
        {
            get
            {
                decimal totalAmount = 0m;
                foreach (OrderDraftPosition item in DraftPositions)
                {
                    totalAmount += item.LineTotal;
                }

                CultureInfo ruCulture = new CultureInfo("ru-RU");
                string formatted = totalAmount.ToString("N2", ruCulture);
                return $"{formatted} ₽";
            }
        }

        public string StockSummaryLine
        {
            get
            {
                if (Shoe == null)
                {
                    return string.Empty;
                }

                return $"Общий остаток: {Shoe.TotalStock} шт. ({Shoe.StockStatusText})";
            }
        }

        private void LoadProductData()
        {
            try
            {
                // При открытии карточки товара всегда перечитываем актуальные данные и остатки из БД.
                ShoeModel? loadedShoe = repository.LoadShoeById(productId, DateTime.Today);
                if (loadedShoe == null)
                {
                    DialogManager.ShowError(
                        "Выбранный товар не найден в базе данных.",
                        "Товар не найден");
                    return;
                }

                Shoe = loadedShoe;
                OnPropertyChanged(nameof(StockSummaryLine));

                List<SizeAvailability> allSizes = repository.LoadShoeSizes(productId);
                if (allSizes.Count == 0)
                {
                    SizeRangeSummary = "Нет данных о размерах на складе.";
                }
                else
                {
                    List<string> labels = allSizes
                        .Select(size => $"{size.SizeText} ({size.AvailableQuantity} шт.)")
                        .ToList();
                    SizeRangeSummary = string.Join(", ", labels);
                }

                AvailableSizes.Clear();
                foreach (SizeAvailability sizeItem in allSizes.Where(size => size.IsAvailable))
                {
                    AvailableSizes.Add(sizeItem);
                }

                HasAvailableSizes = AvailableSizes.Count > 0;
                if (HasAvailableSizes)
                {
                    SelectedSize = AvailableSizes[0];
                }
                else
                {
                    SelectedSize = null;
                    AvailabilityHint = "Нет размеров, доступных для заказа.";
                }
            }
            catch (Exception ex)
            {
                DialogManager.ShowError(
                    $"Не удалось загрузить данные модели из базы данных:\n{ex.Message}",
                    "Ошибка загрузки");
            }
        }

        private void LoadCustomers()
        {
            if (!IsCustomerSelectorVisible)
            {
                return;
            }

            try
            {
                List<UserAccountModel> loadedUsers = repository.LoadAllUsers();
                Customers.Clear();
                foreach (UserAccountModel user in loadedUsers)
                {
                    Customers.Add(user);
                }

                UserAccountModel? preferred = shellViewModel.TargetOrderCustomer ?? shellViewModel.CurrentUser;
                if (preferred != null)
                {
                    SelectedCustomer = Customers.FirstOrDefault(user => user.UserId == preferred.UserId);
                }

                if (SelectedCustomer == null && Customers.Count > 0)
                {
                    SelectedCustomer = Customers[0];
                }
            }
            catch (Exception ex)
            {
                DialogManager.ShowError(
                    $"Не удалось загрузить список клиентов:\n{ex.Message}",
                    "Ошибка загрузки");
            }
        }

        private int GetAlreadyInDraft(int stockItemId)
        {
            OrderDraftPosition? existing = DraftPositions.FirstOrDefault(item => item.StockItemId == stockItemId);
            if (existing == null)
            {
                return 0;
            }

            return existing.Quantity;
        }

        private void UpdateAvailabilityHint()
        {
            if (SelectedSize == null)
            {
                AvailabilityHint = "Нет размеров, доступных для заказа.";
                return;
            }

            int alreadyInDraft = GetAlreadyInDraft(SelectedSize.StockItemId);
            int remaining = SelectedSize.AvailableQuantity - alreadyInDraft;
            if (remaining < 0)
            {
                remaining = 0;
            }

            if (alreadyInDraft > 0)
            {
                AvailabilityHint =
                    $"На складе: {SelectedSize.AvailableQuantity} шт. (в заказе: {alreadyInDraft} шт., можно добавить ещё: {remaining} шт.)";
                return;
            }

            AvailabilityHint = $"Доступно для заказа: {SelectedSize.AvailableQuantity} шт.";
        }

        private void OnDraftChanged()
        {
            OnPropertyChanged(nameof(DraftTotalFormatted));
            UpdateAvailabilityHint();
            shellViewModel.NotifyDraftStateChanged();
        }

        private void ExecuteDecreaseQuantity()
        {
            if (!int.TryParse(QuantityInput.Trim(), out int currentValue))
            {
                QuantityInput = "1";
                return;
            }

            if (currentValue > 1)
            {
                int nextValue = currentValue - 1;
                QuantityInput = nextValue.ToString();
            }
        }

        private void ExecuteIncreaseQuantity()
        {
            if (!int.TryParse(QuantityInput.Trim(), out int currentValue))
            {
                QuantityInput = "1";
                return;
            }

            if (SelectedSize != null)
            {
                int alreadyInDraft = GetAlreadyInDraft(SelectedSize.StockItemId);
                int maxToAdd = SelectedSize.AvailableQuantity - alreadyInDraft;
                if (currentValue >= maxToAdd)
                {
                    DialogManager.ShowWarning(
                        $"Нельзя указать количество больше доступного остатка ({maxToAdd} шт.).",
                        "Превышение остатка");
                    return;
                }
            }

            int nextValue = currentValue + 1;
            QuantityInput = nextValue.ToString();
        }

        private void ExecuteAddPosition()
        {
            if (Shoe == null)
            {
                return;
            }

            if (SelectedSize == null)
            {
                DialogManager.ShowWarning(
                    "Не выбран доступный размер обуви.",
                    "Размер не выбран");
                return;
            }

            if (!int.TryParse(QuantityInput.Trim(), out int requestedQuantity) || requestedQuantity <= 0)
            {
                DialogManager.ShowWarning(
                    "Укажите корректное целое количество пар больше нуля.",
                    "Некорректное количество");
                return;
            }

            int alreadyInDraft = GetAlreadyInDraft(SelectedSize.StockItemId);
            int remainingAllowed = SelectedSize.AvailableQuantity - alreadyInDraft;
            if (requestedQuantity > remainingAllowed)
            {
                DialogManager.ShowError(
                    $"Нельзя заказать {requestedQuantity} шт. размера {SelectedSize.SizeText}.\nНа складе: {SelectedSize.AvailableQuantity} шт. (в заказе уже {alreadyInDraft} шт., доступно для добавления: {remainingAllowed} шт.).",
                    "Недостаточно товара на складе");
                return;
            }

            OrderDraftPosition? existing = DraftPositions.FirstOrDefault(item => item.StockItemId == SelectedSize.StockItemId);
            if (existing != null)
            {
                existing.Quantity += requestedQuantity;
                int index = DraftPositions.IndexOf(existing);
                DraftPositions[index] = existing;
            }
            else
            {
                OrderDraftPosition newPosition = new OrderDraftPosition();
                newPosition.StockItemId = SelectedSize.StockItemId;
                newPosition.ProductId = Shoe.ProductId;
                newPosition.ProductName = Shoe.ProductName;
                newPosition.ManufacturerName = Shoe.ManufacturerName;
                newPosition.SizeValue = SelectedSize.SizeValue;
                newPosition.Quantity = requestedQuantity;
                newPosition.UnitPrice = Shoe.FinalPrice;
                newPosition.MaxAvailable = SelectedSize.AvailableQuantity;
                DraftPositions.Add(newPosition);
            }

            QuantityInput = "1";
            OnDraftChanged();
        }

        private void ExecuteRemoveDraftPosition(object? parameter)
        {
            if (parameter is not OrderDraftPosition itemToRemove)
            {
                return;
            }

            DraftPositions.Remove(itemToRemove);
        }

        private void ExecuteConfirmOrder()
        {
            if (DraftPositions.Count == 0)
            {
                DialogManager.ShowWarning(
                    "Добавьте хотя бы одну позицию перед подтверждением заказа.",
                    "Заказ пуст");
                return;
            }

            UserAccountModel? orderCustomer = ResolveOrderCustomer();
            if (orderCustomer == null)
            {
                DialogManager.ShowError(
                    "Не определён клиент для оформления заказа. Войдите в систему повторно.",
                    "Ошибка оформления");
                return;
            }

            bool confirmed = DialogManager.ConfirmAction(
                $"Подтвердить оформление заказа от {DateTime.Today:dd.MM.yyyy} для клиента «{orderCustomer.FullName}» на сумму {DraftTotalFormatted}?",
                "Подтверждение заказа");
            if (!confirmed)
            {
                return;
            }

            try
            {
                bool wasManagerFlow = shellViewModel.IsManagerOrderCreation;
                int newOrderId = repository.CreateOrder(orderCustomer.UserId, DateTime.Today, DraftPositions);
                shellViewModel.ClearDraft();

                DialogManager.ShowInformation(
                    $"Заказ № {newOrderId} успешно оформлен от {DateTime.Today:dd.MM.yyyy}.\nОстатки в каталоге обновлены.",
                    "Заказ оформлен");

                if (wasManagerFlow)
                {
                    shellViewModel.NavigateToOrders();
                    return;
                }

                shellViewModel.NavigateToCatalog(clearHistory: true);
            }
            catch (Exception ex)
            {
                DialogManager.ShowError(
                    $"Не удалось оформить заказ:\n{ex.Message}",
                    "Ошибка оформления заказа");
                LoadProductData();
            }
        }

        private UserAccountModel? ResolveOrderCustomer()
        {
            if (IsCustomerSelectorVisible && SelectedCustomer != null)
            {
                return SelectedCustomer;
            }

            return shellViewModel.CurrentUser;
        }

        private void ExecuteBackToCatalog()
        {
            shellViewModel.NavigateToCatalog(clearHistory: false);
        }

        private void ExecuteCancelOrder()
        {
            if (DraftPositions.Count > 0)
            {
                bool confirmed = DialogManager.ConfirmAction(
                    "Вы уверены, что хотите отказаться от оформления заказа? Все выбранные позиции будут сброшены.",
                    "Отказ от заказа");
                if (!confirmed)
                {
                    return;
                }
            }

            bool wasManagerFlow = shellViewModel.IsManagerOrderCreation;
            shellViewModel.ClearDraft();

            if (wasManagerFlow)
            {
                shellViewModel.NavigateToOrders();
                return;
            }

            shellViewModel.NavigateToCatalog(clearHistory: true);
        }
    }
}
