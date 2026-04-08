using Dapper;
using Microsoft.Data.SqlClient;
using SV21T1020743.DataLayers.Interfaces;
using SV21T1020743.Models.Common;
using SV21T1020743.Models.Catalog;

namespace SV21T1020743.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các thao tác xử lý dữ liệu cho thực thể Category (Loại hàng) trên cơ sở dữ liệu SQL Server.
    /// Kế thừa từ giao diện IGenericRepository.
    /// </summary>
    public class CategoryRepository : IGenericRepository<Category>
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo repository với chuỗi kết nối
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối đến CSDL SQL Server</param>
        public CategoryRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Thêm mới một loại hàng vào bảng Categories
        /// </summary>
        /// <param name="data">Dữ liệu loại hàng cần bổ sung</param>
        /// <returns>Mã của loại hàng vừa được bổ sung (CategoryID)</returns>
        public async Task<int> AddAsync(Category data)
        {
            int id = 0;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO Categories (CategoryName, Description)
                VALUES (@CategoryName, @Description);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            id = await connection.ExecuteScalarAsync<int>(sql, data);
            return id;
        }

        /// <summary>
        /// Xóa loại hàng dựa vào mã (id)
        /// </summary>
        /// <param name="id">Mã loại hàng cần xóa</param>
        /// <returns>Trả về true nếu xóa thành công, ngược lại trả về false</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"DELETE FROM Categories WHERE CategoryID = @id;";

            result = await connection.ExecuteAsync(sql, new { id }) > 0;
            return result;
        }

        /// <summary>
        /// Lấy thông tin của một loại hàng theo mã (id)
        /// </summary>
        /// <param name="id">Mã của loại hàng</param>
        /// <returns>Đối tượng Category hoặc null nếu không tồn tại dữ liệu</returns>
        public async Task<Category?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT * FROM Categories WHERE CategoryID = @id;";

            var data = await connection.QueryFirstOrDefaultAsync<Category>(sql, new { id });
            return data;
        }

        /// <summary>
        /// Kiểm tra xem loại hàng có đang được sử dụng ở các dữ liệu liên quan hay không (Ví dụ: Sản phẩm)
        /// </summary>
        /// <param name="id">Mã loại hàng</param>
        /// <returns>Trả về true nếu đã có sản phẩm thuộc loại hàng này, ngược lại false</returns>
        public async Task<bool> IsUsedAsync(int id)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                IF EXISTS(SELECT * FROM Products WHERE CategoryID = @id)
                    SELECT 1
                ELSE
                    SELECT 0;";

            result = await connection.ExecuteScalarAsync<bool>(sql, new { id });
            return result;
        }

        /// <summary>
        /// Truy vấn, tìm kiếm và trả về danh sách loại hàng dưới dạng phân trang
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm và phân trang (PaginationSearchInput)</param>
        /// <returns>Một PagedResult chứa danh sách các loại hàng trên trang yêu cầu</returns>
        public async Task<PagedResult<Category>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            string searchValue = input.SearchValue ?? "";

            // Câu lệnh đếm tổng số dòng tìm được
            string sqlCount = @"
                SELECT COUNT(*) 
                FROM Categories 
                WHERE (@SearchValue = N'') 
                   OR (CategoryName LIKE N'%' + @SearchValue + N'%') 
                   OR (Description LIKE N'%' + @SearchValue + N'%');";

            int rowCount = await connection.ExecuteScalarAsync<int>(sqlCount, new { SearchValue = searchValue });

            string sqlList;

            // Xử lý phân trang
            if (input.PageSize > 0)
            {
                sqlList = @"
                    SELECT * FROM Categories 
                    WHERE (@SearchValue = N'') 
                       OR (CategoryName LIKE N'%' + @SearchValue + N'%') 
                       OR (Description LIKE N'%' + @SearchValue + N'%')
                    ORDER BY CategoryName
                    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";
            }
            else // Không phân trang khi PageSize = 0
            {
                sqlList = @"
                    SELECT * FROM Categories 
                    WHERE (@SearchValue = N'') 
                       OR (CategoryName LIKE N'%' + @SearchValue + N'%') 
                       OR (Description LIKE N'%' + @SearchValue + N'%')
                    ORDER BY CategoryName;";
            }

            var dataItems = await connection.QueryAsync<Category>(sqlList, new
            {
                SearchValue = searchValue,
                Offset = input.Offset,
                PageSize = input.PageSize
            });

            return new PagedResult<Category>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = dataItems.ToList()
            };
        }

        /// <summary>
        /// Cập nhật thông tin của một loại hàng
        /// </summary>
        /// <param name="data">Dữ liệu loại hàng mới cần cập nhật</param>
        /// <returns>Trả về true nếu cập nhật thành công, ngược lại trả về false</returns>
        public async Task<bool> UpdateAsync(Category data)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Categories 
                SET CategoryName = @CategoryName, 
                    Description = @Description
                WHERE CategoryID = @CategoryID;";

            result = await connection.ExecuteAsync(sql, data) > 0;
            return result;
        }
    }
}