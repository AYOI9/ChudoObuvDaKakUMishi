using System.Collections.ObjectModel;
using ChudoObuvStore.Infrastructure;
using ChudoObuvStore.Models;

namespace ChudoObuvStore.ViewModels
{
    public class OrdersManagementViewModel : BaseViewModel
    {
        private readonly MainWindowViewModel shellViewModel;
        private readonly OrderRepository repository;

        private OrderRecord? selectedOrder;
        private OrderPositionModel? selectedOrderPosition;
        private UserAccountModel? selectedNewOrderCustomer;
        private DateTime? editedOrderDate;
        private string selectedOrderTitle = "Выберите заказ из списка слева";
        private string orderTotalFormatted = "0,00 ₽";

        public OrdersManagementViewModel(MainWindowViewModel shellViewModel, OrderRepository repository)
        {
            this.shellViewModel = shellViewModel;
            this.repository = repository;

            Orders = new ObservableCollection<OrderRecord>();
            OrderPositions = new ObservableCollection<OrderPositionModel>();
            Customers = new ObservableCollection<UserAccountModel>();

            CreateOrderCommand = new RelayCommand(ExecuteCreateOrder);
            DeleteOrderCommand = new RelayCommand(ExecuteDeleteOrder);
            SaveOrderDateCommand = new RelayCommand(ExecuteSaveOrderDate);
            DeleteOrderPositionCommand = new RelayCommand(ExecuteDeleteOrderPosition);

            ReloadAll();
        }

        public override string PageTitle
        {
            get
            {
                return "Управление заказами";
            }
        }

        public ObservableCollection<OrderRecord> Orders { get; }
        public ObservableCollection<OrderPositionModel> OrderPositions { get; }
        public ObservableCollection<UserAccountModel> Customers { get; }

        public RelayCommand CreateOrderCommand { get; }
        public RelayCommand DeleteOrderCommand { get; }
        public RelayCommand SaveOrderDateCommand { get; }
        public RelayCommand DeleteOrderPositionCommand { get; }

        public bool IsAdmin
        {
            get
            {
                return shellViewModel.CurrentUser != null && shellViewModel.CurrentUser.IsAdmin;
            }
        }

        public UserAccountModel? SelectedNewOrderCustomer
        {
            get
            {
                return selectedNewOrderCustomer;
            }
            set
            {
                SetProperty(ref selectedNewOrderCustomer, value);
            }
        }

        public OrderRecord? SelectedOrder
        {
            get
            {
                return selectedOrder;
            }
            set
            {
                if (SetProperty(ref selectedOrder, value))
                {
                    LoadSelectedOrderDetails();
                }
            }
        }

        public OrderPositionModel? SelectedOrderPosition
        {
            get
            {
                return selectedOrderPosition;
            }
            set
            {
                SetProperty(ref selectedOrderPosition, value);
            }
        }

        public DateTime? EditedOrderDate
        {
            get
            {
                return editedOrderDate;
            }
            set
            {
                SetProperty(ref editedOrderDate, value);
            }
        }

        public string SelectedOrderTitle
        {
            get
            {
                return selectedOrderTitle;
            }
            private set
            {
                SetProperty(ref selectedOrderTitle, value);
            }
        }

        public string OrderTotalFormatted
        {
            get
            {
                return orderTotalFormatted;
            }
            private set
            {
                SetProperty(ref orderTotalFormatted, value);
            }
        }

        public void ReloadAll()
        {
            LoadCustomers();
            LoadOrdersList(null);
        }

        private void LoadCustomers()
        {
            try
            {
                List<UserAccountModel> users = repository.LoadAllUsers();
                Customers.Clear();
                foreach (UserAccountModel user in users)
                {
                    Customers.Add(user);
                }

                if (Customers.Count > 0 && SelectedNewOrderCustomer == null)
                {
                    SelectedNewOrderCustomer = Customers[0];
                }
            }
            catch (Exception ex)
            {
                DialogManager.ShowError(
                    $"Не удалось загрузить список клиентов:\n{ex.Message}",
                    "Ошибка загрузки");
            }
        }

        private void LoadOrdersList(int? selectOrderId)
        {
            try
            {
                List<OrderRecord> loadedOrders = repository.LoadOrders();
                Orders.Clear();
                foreach (OrderRecord order in loadedOrders)
                {
                    Orders.Add(order);
                }

                if (Orders.Count == 0)
                {
                    SelectedOrder = null;
                    return;
                }

                OrderRecord? match = null;
                if (selectOrderId.HasValue)
                {
                    match = Orders.FirstOrDefault(order => order.OrderId == selectOrderId.Value);
                }

                if (match != null)
                {
                    SelectedOrder = match;
                }
                else
                {
                    SelectedOrder = Orders[0];
                }
            }
            catch (Exception ex)
            {
                DialogManager.ShowError(
                    $"Не удалось загрузить список заказов:\n{ex.Message}",
                    "Ошибка загрузки");
            }
        }

        private void LoadSelectedOrderDetails()
        {
            if (SelectedOrder == null)
            {
                SelectedOrderTitle = "Выберите заказ из списка слева";
                OrderPositions.Clear();
                OrderTotalFormatted = "0,00 ₽";
                EditedOrderDate = null;
                return;
            }

            try
            {
                List<OrderPositionModel> positions = repository.LoadOrderPositions(SelectedOrder.OrderId);
                OrderPositions.Clear();
                foreach (OrderPositionModel position in positions)
                {
                    OrderPositions.Add(position);
                }

                SelectedOrderTitle =
                    $"Состав заказа № {SelectedOrder.OrderId} от {SelectedOrder.OrderDateFormatted} — {SelectedOrder.CustomerFullName}";
                OrderTotalFormatted = SelectedOrder.TotalAmountFormatted;
                EditedOrderDate = SelectedOrder.OrderDate;
            }
            catch (Exception ex)
            {
                DialogManager.ShowError(
                    $"Не удалось загрузить состав заказа:\n{ex.Message}",
                    "Ошибка загрузки");
            }
        }

        private void ExecuteCreateOrder()
        {
            if (SelectedNewOrderCustomer == null)
            {
                DialogManager.ShowWarning(
                    "Выберите клиента из выпадающего списка перед созданием заказа.",
                    "Клиент не выбран");
                return;
            }

            if (shellViewModel.DraftPositions.Count > 0)
            {
                bool confirmed = DialogManager.ConfirmAction(
                    "В текущем черновике есть несохранённые позиции. Очистить их и начать новый заказ для выбранного клиента?",
                    "Новый заказ");
                if (!confirmed)
                {
                    return;
                }
            }

            shellViewModel.StartManagerOrderCreation(SelectedNewOrderCustomer);
        }

        private void ExecuteDeleteOrder()
        {
            if (SelectedOrder == null)
            {
                DialogManager.ShowWarning(
                    "Выберите заказ в таблице слева для удаления.",
                    "Заказ не выбран");
                return;
            }

            bool confirmed = DialogManager.ConfirmAction(
                $"Удалить заказ № {SelectedOrder.OrderId} ({SelectedOrder.CustomerFullName})?\nОперация необратима. Все товары из заказа вернутся на склад.",
                "Удаление заказа");
            if (!confirmed)
            {
                return;
            }

            try
            {
                int deletedOrderId = SelectedOrder.OrderId;
                repository.DeleteOrder(deletedOrderId);
                LoadOrdersList(null);
                DialogManager.ShowInformation(
                    $"Заказ № {deletedOrderId} удалён, остатки возвращены на склад.",
                    "Заказ удалён");
            }
            catch (Exception ex)
            {
                DialogManager.ShowError(
                    $"Не удалось удалить заказ:\n{ex.Message}",
                    "Ошибка удаления");
            }
        }

        private void ExecuteSaveOrderDate()
        {
            if (!IsAdmin)
            {
                DialogManager.ShowError(
                    "Редактирование даты заказа доступно только Администратору.",
                    "Доступ запрещён");
                return;
            }

            if (SelectedOrder == null)
            {
                DialogManager.ShowWarning(
                    "Выберите заказ для изменения даты.",
                    "Заказ не выбран");
                return;
            }

            if (!EditedOrderDate.HasValue)
            {
                DialogManager.ShowWarning(
                    "Выберите корректную дату заказа в календаре.",
                    "Некорректная дата");
                return;
            }

            try
            {
                int orderId = SelectedOrder.OrderId;
                DateTime newDate = EditedOrderDate.Value;
                repository.UpdateOrderDate(orderId, newDate);
                LoadOrdersList(orderId);
                DialogManager.ShowInformation(
                    $"Дата заказа № {orderId} изменена на {newDate:dd.MM.yyyy}.",
                    "Дата обновлена");
            }
            catch (Exception ex)
            {
                DialogManager.ShowError(
                    $"Не удалось изменить дату заказа:\n{ex.Message}",
                    "Ошибка обновления");
            }
        }

        private void ExecuteDeleteOrderPosition()
        {
            if (!IsAdmin)
            {
                DialogManager.ShowError(
                    "Удаление товарных позиций из заказа доступно только Администратору.",
                    "Доступ запрещён");
                return;
            }

            if (SelectedOrder == null)
            {
                DialogManager.ShowWarning(
                    "Сначала выберите заказ из списка слева.",
                    "Заказ не выбран");
                return;
            }

            if (SelectedOrderPosition == null)
            {
                DialogManager.ShowWarning(
                    "Выберите товарную позицию в таблице состава заказа для удаления.",
                    "Позиция не выбрана");
                return;
            }

            bool confirmed = DialogManager.ConfirmAction(
                $"Удалить позицию «{SelectedOrderPosition.ProductName}» (размер {SelectedOrderPosition.SizeText}, {SelectedOrderPosition.Quantity} шт.) из заказа № {SelectedOrder.OrderId}?\nТовар вернётся на склад, а итоговая сумма заказа будет пересчитана.",
                "Удаление позиции");
            if (!confirmed)
            {
                return;
            }

            try
            {
                int orderId = SelectedOrder.OrderId;
                repository.DeleteOrderPosition(SelectedOrderPosition.OrderItemId);
                LoadOrdersList(orderId);
                DialogManager.ShowInformation(
                    "Позиция удалена, остатки и сумма заказа пересчитаны.",
                    "Позиция удалена");
            }
            catch (Exception ex)
            {
                DialogManager.ShowError(
                    $"Не удалось удалить позицию заказа:\n{ex.Message}",
                    "Ошибка удаления");
            }
        }
    }
}
