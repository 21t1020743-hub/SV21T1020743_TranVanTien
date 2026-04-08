using Dapper;
using Microsoft.Data.SqlClient;
using SV21T1020743.DataLayers.Interfaces;
using SV21T1020743.Models.Common;
using SV21T1020743.Models.Partner;

namespace SV21T1020743.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các thao tác xử lý dữ liệu cho thực thể Customer (Khách hàng) trên cơ sở dữ liệu SQL Server.
    /// Kế thừa từ giao diện ICustomerRepository.
    /// </summary>
    public class CustomerRepository : ICustomerRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo repository với chuỗi kết nối
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối đến CSDL SQL Server</param>
        public CustomerRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Thêm mới một khách hàng vào bảng Customers
        /// </summary>
        /// <param name="data">Dữ liệu khách hàng cần bổ sung</param>
        /// <returns>Mã của khách hàng vừa được bổ sung (CustomerID)</returns>
        public async Task<int> AddAsync(Customer data)
        {
            int id = 0;
            using var connection = new SqlConnection(_connectionString);
            // Lưu ý: Trường Password có trong Database nhưng không có trong Model theo yêu cầu, nên có thể bỏ qua hoặc để NULL mặc định.
            string sql = @"
                INSERT INTO Customers (CustomerName, ContactName, Province, Address, Phone, Email, IsLocked)
                VALUES (@CustomerName, @ContactName, @Province, @Address, @Phone, @Email, @IsLocked);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            id = await connection.ExecuteScalarAsync<int>(sql, data);
            return id;
        }

        /// <summary>
        /// Xóa khách hàng dựa vào mã (id)
        /// </summary>
        /// <param name="id">Mã khách hàng cần xóa</param>
        /// <returns>Trả về true nếu xóa thành công, ngược lại trả về false</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"DELETE FROM Customers WHERE CustomerID = @id;";

            result = await connection.ExecuteAsync(sql, new { id }) > 0;
            return result;
        }

        /// <summary>
        /// Lấy thông tin của một khách hàng theo mã (id)
        /// </summary>
        /// <param name="id">Mã của khách hàng</param>
        /// <returns>Đối tượng Customer hoặc null nếu không tồn tại dữ liệu</returns>
        public async Task<Customer?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT * FROM Customers WHERE CustomerID = @id;";

            var data = await connection.QueryFirstOrDefaultAsync<Customer>(sql, new { id });
            return data;
        }

        /// <summary>
        /// Kiểm tra xem khách hàng có đang được sử dụng ở các dữ liệu liên quan hay không (Ví dụ: Đơn hàng)
        /// </summary>
        /// <param name="id">Mã khách hàng</param>
        /// <returns>Trả về true nếu khách hàng đã có đơn đặt hàng, ngược lại false</returns>
        public async Task<bool> IsUsedAsync(int id)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                IF EXISTS(SELECT * FROM Orders WHERE CustomerID = @id)
                    SELECT 1
                ELSE
                    SELECT 0;";

            result = await connection.ExecuteScalarAsync<bool>(sql, new { id });
            return result;
        }

        /// <summary>
        /// Truy vấn, tìm kiếm và trả về danh sách khách hàng dưới dạng phân trang
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm và phân trang (PaginationSearchInput)</param>
        /// <returns>Một PagedResult chứa danh sách các khách hàng trên trang yêu cầu</returns>
        public async Task<PagedResult<Customer>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            string searchValue = input.SearchValue ?? "";

            // Câu lệnh đếm tổng số dòng tìm được
            string sqlCount = @"
                SELECT COUNT(*) 
                FROM Customers 
                WHERE (@SearchValue = N'') 
                   OR (CustomerName LIKE N'%' + @SearchValue + N'%') 
                   OR (ContactName LIKE N'%' + @SearchValue + N'%')
                   OR (Email LIKE N'%' + @SearchValue + N'%')
                   OR (Phone LIKE N'%' + @SearchValue + N'%');";

            int rowCount = await connection.ExecuteScalarAsync<int>(sqlCount, new { SearchValue = searchValue });

            string sqlList;

            // Xử lý phân trang
            if (input.PageSize > 0)
            {
                sqlList = @"
                    SELECT * FROM Customers 
                    WHERE (@SearchValue = N'') 
                       OR (CustomerName LIKE N'%' + @SearchValue + N'%') 
                       OR (ContactName LIKE N'%' + @SearchValue + N'%')
                       OR (Email LIKE N'%' + @SearchValue + N'%')
                       OR (Phone LIKE N'%' + @SearchValue + N'%')
                    ORDER BY CustomerName
                    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";
            }
            else // Không phân trang khi PageSize = 0
            {
                sqlList = @"
                    SELECT * FROM Customers 
                    WHERE (@SearchValue = N'') 
                       OR (CustomerName LIKE N'%' + @SearchValue + N'%') 
                       OR (ContactName LIKE N'%' + @SearchValue + N'%')
                       OR (Email LIKE N'%' + @SearchValue + N'%')
                       OR (Phone LIKE N'%' + @SearchValue + N'%')
                    ORDER BY CustomerName;";
            }

            var dataItems = await connection.QueryAsync<Customer>(sqlList, new
            {
                SearchValue = searchValue,
                Offset = input.Offset,
                PageSize = input.PageSize
            });

            return new PagedResult<Customer>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = dataItems.ToList()
            };
        }

        /// <summary>
        /// Cập nhật thông tin của một khách hàng
        /// </summary>
        /// <param name="data">Dữ liệu khách hàng mới cần cập nhật</param>
        /// <returns>Trả về true nếu cập nhật thành công, ngược lại trả về false</returns>
        public async Task<bool> UpdateAsync(Customer data)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Customers 
                SET CustomerName = @CustomerName, 
                    ContactName = @ContactName, 
                    Province = @Province, 
                    Address = @Address, 
                    Phone = @Phone, 
                    Email = @Email,
                    IsLocked = @IsLocked
                WHERE CustomerID = @CustomerID;";

            result = await connection.ExecuteAsync(sql, data) > 0;
            return result;
        }

        /// <summary>
        /// Kiểm tra xem một địa chỉ email có hợp lệ hay không (không bị trùng lặp).
        /// </summary>
        /// <param name="email">Email cần kiểm tra</param>
        /// <param name="id">Mã khách hàng. Bằng 0 nếu thêm mới, khác 0 nếu cập nhật.</param>
        /// <returns>Trả về true nếu email hợp lệ (chưa được sử dụng), false nếu đã tồn tại.</returns>
        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                SELECT COUNT(*) 
                FROM Customers 
                WHERE Email = @Email AND CustomerID <> @Id;";

            int count = await connection.ExecuteScalarAsync<int>(sql, new { Email = email, Id = id });

            // Nếu đếm số lượng bản ghi bằng 0 tức là email chưa tồn tại đối với khách hàng khác, hợp lệ.
            return count == 0;
        }
    }
}