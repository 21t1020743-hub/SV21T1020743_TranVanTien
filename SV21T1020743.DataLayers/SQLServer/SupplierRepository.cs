using Dapper;
using Microsoft.Data.SqlClient;
using SV21T1020743.DataLayers.Interfaces;
using SV21T1020743.Models.Common;
using SV21T1020743.Models.Partner;

namespace SV21T1020743.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các thao tác xử lý dữ liệu cho thực thể Supplier (Nhà cung cấp) trên cơ sở dữ liệu SQL Server.
    /// Kế thừa từ giao diện IGenericRepository.
    /// </summary>
    public class SupplierRepository : IGenericRepository<Supplier>
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo repository với chuỗi kết nối
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối đến CSDL SQL Server</param>
        public SupplierRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Thêm mới một nhà cung cấp vào bảng Suppliers
        /// </summary>
        /// <param name="data">Dữ liệu nhà cung cấp cần bổ sung</param>
        /// <returns>Mã của nhà cung cấp vừa được bổ sung (SupplierID)</returns>
        public async Task<int> AddAsync(Supplier data)
        {
            int id = 0;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO Suppliers (SupplierName, ContactName, Province, Address, Phone, Email)
                VALUES (@SupplierName, @ContactName, @Province, @Address, @Phone, @Email);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            id = await connection.ExecuteScalarAsync<int>(sql, data);
            return id;
        }

        /// <summary>
        /// Xóa nhà cung cấp dựa vào mã (id)
        /// </summary>
        /// <param name="id">Mã nhà cung cấp cần xóa</param>
        /// <returns>Trả về true nếu xóa thành công, ngược lại trả về false</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"DELETE FROM Suppliers WHERE SupplierID = @id;";

            result = await connection.ExecuteAsync(sql, new { id }) > 0;
            return result;
        }

        /// <summary>
        /// Lấy thông tin của một nhà cung cấp theo mã (id)
        /// </summary>
        /// <param name="id">Mã của nhà cung cấp</param>
        /// <returns>Đối tượng Supplier hoặc null nếu không tồn tại dữ liệu</returns>
        public async Task<Supplier?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT * FROM Suppliers WHERE SupplierID = @id;";

            var data = await connection.QueryFirstOrDefaultAsync<Supplier>(sql, new { id });
            return data;
        }

        /// <summary>
        /// Kiểm tra xem nhà cung cấp có đang được sử dụng ở các dữ liệu liên quan hay không (Ví dụ: Sản phẩm)
        /// </summary>
        /// <param name="id">Mã nhà cung cấp</param>
        /// <returns>Trả về true nếu đã có sản phẩm thuộc nhà cung cấp, ngược lại false</returns>
        public async Task<bool> IsUsedAsync(int id)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                IF EXISTS(SELECT * FROM Products WHERE SupplierID = @id)
                    SELECT 1
                ELSE
                    SELECT 0;";

            result = await connection.ExecuteScalarAsync<bool>(sql, new { id });
            return result;
        }

        /// <summary>
        /// Truy vấn, tìm kiếm và trả về danh sách nhà cung cấp dưới dạng phân trang
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm và phân trang (PaginationSearchInput)</param>
        /// <returns>Một PagedResult chứa danh sách các nhà cung cấp trên trang yêu cầu</returns>
        public async Task<PagedResult<Supplier>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            string searchValue = input.SearchValue ?? "";

            // Câu lệnh đếm tổng số dòng tìm được
            string sqlCount = @"
                SELECT COUNT(*) 
                FROM Suppliers 
                WHERE (@SearchValue = N'') 
                   OR (SupplierName LIKE N'%' + @SearchValue + N'%') 
                   OR (ContactName LIKE N'%' + @SearchValue + N'%');";

            int rowCount = await connection.ExecuteScalarAsync<int>(sqlCount, new { SearchValue = searchValue });

            string sqlList = @"";

            // Xử lý phân trang
            if (input.PageSize > 0)
            {
                sqlList = @"
                    SELECT * FROM Suppliers 
                    WHERE (@SearchValue = N'') 
                       OR (SupplierName LIKE N'%' + @SearchValue + N'%') 
                       OR (ContactName LIKE N'%' + @SearchValue + N'%')
                    ORDER BY SupplierName
                    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";
            }
            else // Không phân trang khi PageSize = 0
            {
                sqlList = @"
                    SELECT * FROM Suppliers 
                    WHERE (@SearchValue = N'') 
                       OR (SupplierName LIKE N'%' + @SearchValue + N'%') 
                       OR (ContactName LIKE N'%' + @SearchValue + N'%')
                    ORDER BY SupplierName;";
            }

            var dataItems = await connection.QueryAsync<Supplier>(sqlList, new
            {
                SearchValue = searchValue,
                Offset = input.Offset,
                PageSize = input.PageSize
            });

            return new PagedResult<Supplier>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = dataItems.ToList()
            };
        }

        /// <summary>
        /// Cập nhật thông tin của một nhà cung cấp
        /// </summary>
        /// <param name="data">Dữ liệu nhà cung cấp mới cần cập nhật</param>
        /// <returns>Trả về true nếu cập nhật thành công, ngược lại trả về false</returns>
        public async Task<bool> UpdateAsync(Supplier data)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Suppliers 
                SET SupplierName = @SupplierName, 
                    ContactName = @ContactName, 
                    Province = @Province, 
                    Address = @Address, 
                    Phone = @Phone, 
                    Email = @Email
                WHERE SupplierID = @SupplierID;";

            result = await connection.ExecuteAsync(sql, data) > 0;
            return result;
        }
    }
}