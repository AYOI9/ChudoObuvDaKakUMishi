using ChudoObuvStore.Models;
using Npgsql;
using NpgsqlTypes;

namespace ChudoObuvStore.Infrastructure
{
    public class OrderRepository
    {
        private static NpgsqlConnection OpenConnection()
        {
            string connectionString = ConfigReader.GetConnectionString();
            NpgsqlConnection connection = new NpgsqlConnection(connectionString);
            connection.Open();
            return connection;
        }

        public UserAccountModel? FindUserByLogin(string login)
        {
            using NpgsqlConnection connection = OpenConnection();
            const string sql = @"
                SELECT
                    u.user_id,
                    u.last_name,
                    u.first_name,
                    COALESCE(u.middle_name, '') AS middle_name,
                    u.login,
                    r.role_name
                FROM users u
                INNER JOIN roles r ON r.role_id = u.role_id
                WHERE u.login = @Login
                LIMIT 1;";

            using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Login", login.Trim());

            using NpgsqlDataReader reader = command.ExecuteReader();
            if (!reader.Read())
            {
                return null;
            }

            UserAccountModel user = new UserAccountModel();
            user.UserId = reader.GetInt32(0);
            user.LastName = reader.GetString(1);
            user.FirstName = reader.GetString(2);
            user.MiddleName = reader.GetString(3);
            user.Login = reader.GetString(4);
            user.RoleName = reader.GetString(5);
            return user;
        }

        public List<UserAccountModel> LoadAllUsers()
        {
            List<UserAccountModel> users = new List<UserAccountModel>();
            using NpgsqlConnection connection = OpenConnection();
            const string sql = @"
                SELECT
                    u.user_id,
                    u.last_name,
                    u.first_name,
                    COALESCE(u.middle_name, '') AS middle_name,
                    u.login,
                    r.role_name
                FROM users u
                INNER JOIN roles r ON r.role_id = u.role_id
                ORDER BY u.last_name, u.first_name, u.middle_name;";

            using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            using NpgsqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                UserAccountModel user = new UserAccountModel();
                user.UserId = reader.GetInt32(0);
                user.LastName = reader.GetString(1);
                user.FirstName = reader.GetString(2);
                user.MiddleName = reader.GetString(3);
                user.Login = reader.GetString(4);
                user.RoleName = reader.GetString(5);
                users.Add(user);
            }

            return users;
        }

        public List<CategoryModel> LoadCategories()
        {
            List<CategoryModel> categories = new List<CategoryModel>();
            CategoryModel allCategoriesItem = new CategoryModel();
            allCategoriesItem.CategoryId = 0;
            allCategoriesItem.CategoryName = "Все категории";
            categories.Add(allCategoriesItem);

            using NpgsqlConnection connection = OpenConnection();
            const string sql = @"
                SELECT category_id, category_name
                FROM categories
                ORDER BY category_name;";

            using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            using NpgsqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                CategoryModel category = new CategoryModel();
                category.CategoryId = reader.GetInt32(0);
                category.CategoryName = reader.GetString(1);
                categories.Add(category);
            }

            return categories;
        }

        public List<ShoeModel> LoadCatalogShoes(DateTime calculationDate)
        {
            (DateTime prevStart, DateTime prevEnd) = PricingAndStockRules.GetPreviousCalendarMonthBounds(calculationDate);
            List<ShoeModel> shoes = new List<ShoeModel>();

            using NpgsqlConnection connection = OpenConnection();
            const string sql = @"
                SELECT
                    p.product_id,
                    c.category_id,
                    c.category_name,
                    sc.subcategory_name,
                    m.manufacturer_name,
                    p.product_name,
                    COALESCE(p.description, '') AS description,
                    COALESCE(p.composition, '') AS composition,
                    COALESCE(p.image_file_name, '') AS image_file_name,
                    p.base_price,
                    COALESCE((
                        SELECT SUM(si.available_quantity)::integer
                        FROM stock_items si
                        WHERE si.product_id = p.product_id
                    ), 0) AS total_stock,
                    CASE WHEN EXISTS (
                        SELECT 1
                        FROM order_items oi
                        INNER JOIN orders o ON o.order_id = oi.order_id
                        INNER JOIN stock_items si ON si.stock_item_id = oi.stock_item_id
                        WHERE si.product_id = p.product_id
                          AND o.order_date >= @PrevStart
                          AND o.order_date <= @PrevEnd
                    ) THEN 1 ELSE 0 END AS has_orders_in_prev_month
                FROM products p
                INNER JOIN categories c ON c.category_id = p.category_id
                INNER JOIN subcategories sc ON sc.subcategory_id = p.subcategory_id
                INNER JOIN manufacturers m ON m.manufacturer_id = p.manufacturer_id
                ORDER BY p.product_id;";

            using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            command.Parameters.Add("@PrevStart", NpgsqlDbType.Date).Value = prevStart.Date;
            command.Parameters.Add("@PrevEnd", NpgsqlDbType.Date).Value = prevEnd.Date;

            using NpgsqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                ShoeModel shoe = MapShoeModel(reader);
                shoes.Add(shoe);
            }

            return shoes;
        }

        public ShoeModel? LoadShoeById(int productId, DateTime calculationDate)
        {
            (DateTime prevStart, DateTime prevEnd) = PricingAndStockRules.GetPreviousCalendarMonthBounds(calculationDate);

            using NpgsqlConnection connection = OpenConnection();
            const string sql = @"
                SELECT
                    p.product_id,
                    c.category_id,
                    c.category_name,
                    sc.subcategory_name,
                    m.manufacturer_name,
                    p.product_name,
                    COALESCE(p.description, '') AS description,
                    COALESCE(p.composition, '') AS composition,
                    COALESCE(p.image_file_name, '') AS image_file_name,
                    p.base_price,
                    COALESCE((
                        SELECT SUM(si.available_quantity)::integer
                        FROM stock_items si
                        WHERE si.product_id = p.product_id
                    ), 0) AS total_stock,
                    CASE WHEN EXISTS (
                        SELECT 1
                        FROM order_items oi
                        INNER JOIN orders o ON o.order_id = oi.order_id
                        INNER JOIN stock_items si ON si.stock_item_id = oi.stock_item_id
                        WHERE si.product_id = p.product_id
                          AND o.order_date >= @PrevStart
                          AND o.order_date <= @PrevEnd
                    ) THEN 1 ELSE 0 END AS has_orders_in_prev_month
                FROM products p
                INNER JOIN categories c ON c.category_id = p.category_id
                INNER JOIN subcategories sc ON sc.subcategory_id = p.subcategory_id
                INNER JOIN manufacturers m ON m.manufacturer_id = p.manufacturer_id
                WHERE p.product_id = @ProductId;";

            using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("@ProductId", productId);
            command.Parameters.Add("@PrevStart", NpgsqlDbType.Date).Value = prevStart.Date;
            command.Parameters.Add("@PrevEnd", NpgsqlDbType.Date).Value = prevEnd.Date;

            using NpgsqlDataReader reader = command.ExecuteReader();
            if (!reader.Read())
            {
                return null;
            }

            return MapShoeModel(reader);
        }

        public List<SizeAvailability> LoadShoeSizes(int productId)
        {
            List<SizeAvailability> sizes = new List<SizeAvailability>();
            using NpgsqlConnection connection = OpenConnection();
            const string sql = @"
                SELECT
                    si.stock_item_id,
                    sz.size_id,
                    sz.size_value,
                    si.available_quantity
                FROM stock_items si
                INNER JOIN sizes sz ON sz.size_id = si.size_id
                WHERE si.product_id = @ProductId
                ORDER BY sz.size_value;";

            using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("@ProductId", productId);

            using NpgsqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                SizeAvailability sizeItem = new SizeAvailability();
                sizeItem.StockItemId = reader.GetInt32(0);
                sizeItem.SizeId = reader.GetInt32(1);
                sizeItem.SizeValue = reader.GetDecimal(2);
                sizeItem.AvailableQuantity = reader.GetInt32(3);
                sizes.Add(sizeItem);
            }

            return sizes;
        }

        public int CreateOrder(int userId, DateTime orderDate, IEnumerable<OrderDraftPosition> positions)
        {
            List<OrderDraftPosition> positionList = positions.ToList();
            if (positionList.Count == 0)
            {
                throw new InvalidOperationException("Невозможно оформить пустой заказ.");
            }

            using NpgsqlConnection connection = OpenConnection();
            using NpgsqlTransaction transaction = connection.BeginTransaction();
            try
            {
                const string insertOrderSql = @"
                    INSERT INTO orders (order_date, user_id)
                    VALUES (@OrderDate, @UserId)
                    RETURNING order_id;";

                int createdOrderId;
                using (NpgsqlCommand orderCommand = new NpgsqlCommand(insertOrderSql, connection, transaction))
                {
                    orderCommand.Parameters.Add("@OrderDate", NpgsqlDbType.Date).Value = orderDate.Date;
                    orderCommand.Parameters.AddWithValue("@UserId", userId);
                    object? result = orderCommand.ExecuteScalar();
                    createdOrderId = Convert.ToInt32(result);
                }

                // Списываем остатки в транзакции: при нехватке товара откатываем весь заказ целиком.
                const string updateStockSql = @"
                    UPDATE stock_items
                    SET available_quantity = available_quantity - @Quantity
                    WHERE stock_item_id = @StockItemId
                      AND available_quantity >= @Quantity;";

                const string insertItemSql = @"
                    INSERT INTO order_items (order_id, stock_item_id, quantity, unit_price)
                    VALUES (@OrderId, @StockItemId, @Quantity, @UnitPrice);";

                foreach (OrderDraftPosition position in positionList)
                {
                    using (NpgsqlCommand stockCommand = new NpgsqlCommand(updateStockSql, connection, transaction))
                    {
                        stockCommand.Parameters.AddWithValue("@StockItemId", position.StockItemId);
                        stockCommand.Parameters.AddWithValue("@Quantity", position.Quantity);
                        int rowsAffected = stockCommand.ExecuteNonQuery();
                        if (rowsAffected == 0)
                        {
                            throw new InvalidOperationException(
                                $"Недостаточно товара «{position.ProductName}» (размер {position.SizeText}) на складе.");
                        }
                    }

                    using (NpgsqlCommand itemCommand = new NpgsqlCommand(insertItemSql, connection, transaction))
                    {
                        itemCommand.Parameters.AddWithValue("@OrderId", createdOrderId);
                        itemCommand.Parameters.AddWithValue("@StockItemId", position.StockItemId);
                        itemCommand.Parameters.AddWithValue("@Quantity", position.Quantity);
                        itemCommand.Parameters.AddWithValue("@UnitPrice", position.UnitPrice);
                        itemCommand.ExecuteNonQuery();
                    }
                }

                transaction.Commit();
                return createdOrderId;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public List<OrderRecord> LoadOrders()
        {
            List<OrderRecord> orders = new List<OrderRecord>();
            using NpgsqlConnection connection = OpenConnection();
            const string sql = @"
                SELECT
                    order_id,
                    order_date,
                    user_id,
                    customer_full_name,
                    total_amount
                FROM v_order_totals
                ORDER BY order_date DESC, order_id DESC;";

            using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            using NpgsqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                OrderRecord order = new OrderRecord();
                order.OrderId = reader.GetInt32(0);
                order.OrderDate = ReadDate(reader, 1);
                order.UserId = reader.GetInt32(2);
                order.CustomerFullName = reader.GetString(3);
                order.TotalAmount = reader.GetDecimal(4);
                orders.Add(order);
            }

            return orders;
        }

        public List<OrderPositionModel> LoadOrderPositions(int orderId)
        {
            List<OrderPositionModel> positions = new List<OrderPositionModel>();
            using NpgsqlConnection connection = OpenConnection();
            const string sql = @"
                SELECT
                    oi.order_item_id,
                    oi.order_id,
                    oi.stock_item_id,
                    p.product_name,
                    m.manufacturer_name,
                    sz.size_value,
                    oi.quantity,
                    oi.unit_price
                FROM order_items oi
                INNER JOIN stock_items si ON si.stock_item_id = oi.stock_item_id
                INNER JOIN products p ON p.product_id = si.product_id
                INNER JOIN manufacturers m ON m.manufacturer_id = p.manufacturer_id
                INNER JOIN sizes sz ON sz.size_id = si.size_id
                WHERE oi.order_id = @OrderId
                ORDER BY oi.order_item_id;";

            using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("@OrderId", orderId);

            using NpgsqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                OrderPositionModel position = new OrderPositionModel();
                position.OrderItemId = reader.GetInt32(0);
                position.OrderId = reader.GetInt32(1);
                position.StockItemId = reader.GetInt32(2);
                position.ProductName = reader.GetString(3);
                position.ManufacturerName = reader.GetString(4);
                position.SizeValue = reader.GetDecimal(5);
                position.Quantity = reader.GetInt32(6);
                position.UnitPrice = reader.GetDecimal(7);
                positions.Add(position);
            }

            return positions;
        }

        public void UpdateOrderDate(int orderId, DateTime newDate)
        {
            using NpgsqlConnection connection = OpenConnection();
            const string sql = @"
                UPDATE orders
                SET order_date = @OrderDate
                WHERE order_id = @OrderId;";

            using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            command.Parameters.Add("@OrderDate", NpgsqlDbType.Date).Value = newDate.Date;
            command.Parameters.AddWithValue("@OrderId", orderId);
            command.ExecuteNonQuery();
        }

        public void DeleteOrder(int orderId)
        {
            using NpgsqlConnection connection = OpenConnection();
            using NpgsqlTransaction transaction = connection.BeginTransaction();
            try
            {
                List<(int StockItemId, int Quantity)> itemsToRestore = new List<(int, int)>();
                const string selectSql = @"
                    SELECT stock_item_id, quantity
                    FROM order_items
                    WHERE order_id = @OrderId;";

                using (NpgsqlCommand selectCommand = new NpgsqlCommand(selectSql, connection, transaction))
                {
                    selectCommand.Parameters.AddWithValue("@OrderId", orderId);
                    using NpgsqlDataReader reader = selectCommand.ExecuteReader();
                    while (reader.Read())
                    {
                        int stockItemId = reader.GetInt32(0);
                        int quantity = reader.GetInt32(1);
                        itemsToRestore.Add((stockItemId, quantity));
                    }
                }

                // Возвращаем остатки на склад перед удалением заказа.
                const string restoreSql = @"
                    UPDATE stock_items
                    SET available_quantity = available_quantity + @Quantity
                    WHERE stock_item_id = @StockItemId;";

                foreach ((int stockItemId, int quantity) in itemsToRestore)
                {
                    using NpgsqlCommand restoreCommand = new NpgsqlCommand(restoreSql, connection, transaction);
                    restoreCommand.Parameters.AddWithValue("@StockItemId", stockItemId);
                    restoreCommand.Parameters.AddWithValue("@Quantity", quantity);
                    restoreCommand.ExecuteNonQuery();
                }

                const string deleteItemsSql = "DELETE FROM order_items WHERE order_id = @OrderId;";
                using (NpgsqlCommand deleteItemsCommand = new NpgsqlCommand(deleteItemsSql, connection, transaction))
                {
                    deleteItemsCommand.Parameters.AddWithValue("@OrderId", orderId);
                    deleteItemsCommand.ExecuteNonQuery();
                }

                const string deleteOrderSql = "DELETE FROM orders WHERE order_id = @OrderId;";
                using (NpgsqlCommand deleteOrderCommand = new NpgsqlCommand(deleteOrderSql, connection, transaction))
                {
                    deleteOrderCommand.Parameters.AddWithValue("@OrderId", orderId);
                    deleteOrderCommand.ExecuteNonQuery();
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public void DeleteOrderPosition(int orderItemId)
        {
            using NpgsqlConnection connection = OpenConnection();
            using NpgsqlTransaction transaction = connection.BeginTransaction();
            try
            {
                int stockItemId = 0;
                int quantity = 0;
                bool found = false;

                const string selectSql = @"
                    SELECT stock_item_id, quantity
                    FROM order_items
                    WHERE order_item_id = @OrderItemId;";

                using (NpgsqlCommand selectCommand = new NpgsqlCommand(selectSql, connection, transaction))
                {
                    selectCommand.Parameters.AddWithValue("@OrderItemId", orderItemId);
                    using NpgsqlDataReader reader = selectCommand.ExecuteReader();
                    if (reader.Read())
                    {
                        stockItemId = reader.GetInt32(0);
                        quantity = reader.GetInt32(1);
                        found = true;
                    }
                }

                if (!found)
                {
                    throw new InvalidOperationException("Выбранная позиция заказа не найдена или уже удалена.");
                }

                // Возвращаем удалённое количество обратно в остаток.
                const string restoreSql = @"
                    UPDATE stock_items
                    SET available_quantity = available_quantity + @Quantity
                    WHERE stock_item_id = @StockItemId;";

                using (NpgsqlCommand restoreCommand = new NpgsqlCommand(restoreSql, connection, transaction))
                {
                    restoreCommand.Parameters.AddWithValue("@StockItemId", stockItemId);
                    restoreCommand.Parameters.AddWithValue("@Quantity", quantity);
                    restoreCommand.ExecuteNonQuery();
                }

                const string deleteSql = "DELETE FROM order_items WHERE order_item_id = @OrderItemId;";
                using (NpgsqlCommand deleteCommand = new NpgsqlCommand(deleteSql, connection, transaction))
                {
                    deleteCommand.Parameters.AddWithValue("@OrderItemId", orderItemId);
                    deleteCommand.ExecuteNonQuery();
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        private static DateTime ReadDate(NpgsqlDataReader reader, int columnIndex)
        {
            // Npgsql 8+ возвращает колонку PostgreSQL DATE как DateOnly, поэтому приводим к DateTime явно.
            object rawValue = reader.GetValue(columnIndex);
            if (rawValue is DateOnly dateOnlyValue)
            {
                return dateOnlyValue.ToDateTime(TimeOnly.MinValue);
            }

            return Convert.ToDateTime(rawValue);
        }

        private static ShoeModel MapShoeModel(NpgsqlDataReader reader)
        {
            ShoeModel shoe = new ShoeModel();
            shoe.ProductId = reader.GetInt32(0);
            shoe.CategoryId = reader.GetInt32(1);
            shoe.CategoryName = reader.GetString(2);
            shoe.SubcategoryName = reader.GetString(3);
            shoe.ManufacturerName = reader.GetString(4);
            shoe.ProductName = reader.GetString(5);
            shoe.Description = reader.GetString(6);
            shoe.Composition = reader.GetString(7);
            shoe.ImageFileName = reader.GetString(8);
            shoe.BasePrice = reader.GetDecimal(9);
            shoe.TotalStock = reader.GetInt32(10);
            bool hasOrdersInPrevMonth = reader.GetInt32(11) == 1;

            shoe.HasDiscount = !hasOrdersInPrevMonth;
            shoe.FinalPrice = PricingAndStockRules.CalculateDiscountedPrice(shoe.BasePrice, hasOrdersInPrevMonth);
            shoe.StockStatusText = PricingAndStockRules.GetStockStatusLabel(shoe.TotalStock);
            shoe.IsLowStockHighlight = PricingAndStockRules.IsLowStockHighlighted(shoe.TotalStock);
            shoe.ImageFullPath = PricingAndStockRules.ResolveShoeImagePath(shoe.ImageFileName);
            return shoe;
        }
    }
}
