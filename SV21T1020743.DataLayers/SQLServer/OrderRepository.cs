using Dapper;
using Microsoft.Data.SqlClient;
using SV21T1020743.DataLayers.Interfaces;
using SV21T1020743.Models.Common;
using SV21T1020743.Models.Sales;

namespace SV21T1020743.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các thao tác xử lý dữ liệu cho Đơn hàng và Chi tiết đơn hàng trên SQL Server
    /// </summary>
    public class OrderRepository : IOrderRepository
    {
        private readonly string _connectionString;

        public OrderRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<int> AddAsync(Order data)
        {
            int id = 0;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO Orders (CustomerID, OrderTime, DeliveryProvince, DeliveryAddress, EmployeeID, Status)
                VALUES (@CustomerID, GETDATE(), @DeliveryProvince, @DeliveryAddress, @EmployeeID, @Status);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            id = await connection.ExecuteScalarAsync<int>(sql, data);
            return id;
        }

        public async Task<bool> UpdateAsync(Order data)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Orders 
                SET CustomerID = @CustomerID,
                    DeliveryProvince = @DeliveryProvince,
                    DeliveryAddress = @DeliveryAddress,
                    EmployeeID = @EmployeeID,
                    AcceptTime = @AcceptTime,
                    ShipperID = @ShipperID,
                    ShippedTime = @ShippedTime,
                    FinishedTime = @FinishedTime,
                    Status = @Status
                WHERE OrderID = @OrderID;";

            result = await connection.ExecuteAsync(sql, data) > 0;
            return result;
        }

        public async Task<bool> DeleteAsync(int orderID)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            // Xóa chi tiết đơn hàng trước khi xóa đơn hàng để tránh lỗi khóa ngoại
            string sql = @"
                DELETE FROM OrderDetails WHERE OrderID = @OrderID;
                DELETE FROM Orders WHERE OrderID = @OrderID;";

            result = await connection.ExecuteAsync(sql, new { OrderID = orderID }) > 0;
            return result;
        }

        public async Task<OrderViewInfo?> GetAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                SELECT o.*,
                       c.CustomerName, c.ContactName AS CustomerContactName, c.Address AS CustomerAddress, c.Phone AS CustomerPhone, c.Email AS CustomerEmail,
                       e.FullName AS EmployeeName,
                       s.ShipperName, s.Phone AS ShipperPhone
                FROM Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
                WHERE o.OrderID = @OrderID;";

            var data = await connection.QueryFirstOrDefaultAsync<OrderViewInfo>(sql, new { OrderID = orderID });
            return data;
        }

        public async Task<PagedResult<OrderViewInfo>> ListAsync(OrderSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);
            string searchValue = input.SearchValue ?? "";

            // Xây dựng điều kiện lọc
            string filterCondition = @"
                (@Status = 0 OR o.Status = @Status)
                AND (@FromTime IS NULL OR o.OrderTime >= @FromTime)
                AND (@ToTime IS NULL OR o.OrderTime <= @ToTime)
                AND (@SearchValue = N'' OR c.CustomerName LIKE N'%' + @SearchValue + N'%' OR s.ShipperName LIKE N'%' + @SearchValue + N'%')";

            // Câu lệnh đếm
            string sqlCount = $@"
                SELECT COUNT(*) 
                FROM Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
                WHERE {filterCondition}";

            // Lấy dữ liệu
            string sqlList = $@"
                SELECT o.*,
                       c.CustomerName, c.ContactName AS CustomerContactName, c.Address AS CustomerAddress, c.Phone AS CustomerPhone, c.Email AS CustomerEmail,
                       e.FullName AS EmployeeName,
                       s.ShipperName, s.Phone AS ShipperPhone
                FROM Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
                WHERE {filterCondition}
                ORDER BY o.OrderTime DESC"; // Đơn hàng mới nhất lên đầu

            if (input.PageSize > 0)
            {
                sqlList += " OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";
            }

            var parameters = new
            {
                Status = (int)input.Status, // Ép kiểu Enum về int
                FromTime = input.DateFrom,
                ToTime = input.DateTo,
                SearchValue = searchValue,
                Offset = input.Offset,
                PageSize = input.PageSize
            };

            int rowCount = await connection.ExecuteScalarAsync<int>(sqlCount, parameters);
            var dataItems = await connection.QueryAsync<OrderViewInfo>(sqlList, parameters);

            return new PagedResult<OrderViewInfo>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = dataItems.ToList()
            };
        }

        #region Xử lý chi tiết đơn hàng (Order Details)

        public async Task<bool> AddDetailAsync(OrderDetail data)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO OrderDetails (OrderID, ProductID, Quantity, SalePrice)
                VALUES (@OrderID, @ProductID, @Quantity, @SalePrice);";

            result = await connection.ExecuteAsync(sql, data) > 0;
            return result;
        }

        public async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"DELETE FROM OrderDetails WHERE OrderID = @OrderID AND ProductID = @ProductID;";

            result = await connection.ExecuteAsync(sql, new { OrderID = orderID, ProductID = productID }) > 0;
            return result;
        }

        public async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                SELECT od.*, p.ProductName, p.Photo, p.Unit
                FROM OrderDetails od
                JOIN Products p ON od.ProductID = p.ProductID
                WHERE od.OrderID = @OrderID AND od.ProductID = @ProductID;";

            var data = await connection.QueryFirstOrDefaultAsync<OrderDetailViewInfo>(sql, new { OrderID = orderID, ProductID = productID });
            return data;
        }

        public async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                SELECT od.*, p.ProductName, p.Photo, p.Unit
                FROM OrderDetails od
                JOIN Products p ON od.ProductID = p.ProductID
                WHERE od.OrderID = @OrderID;";

            var data = await connection.QueryAsync<OrderDetailViewInfo>(sql, new { OrderID = orderID });
            return data.ToList();
        }

        public async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE OrderDetails
                SET Quantity = @Quantity,
                    SalePrice = @SalePrice
                WHERE OrderID = @OrderID AND ProductID = @ProductID;";

            result = await connection.ExecuteAsync(sql, data) > 0;
            return result;
        }

        #endregion
    }
}