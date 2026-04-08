using Dapper;
using Microsoft.Data.SqlClient;
using SV21T1020743.DataLayers.Interfaces;
using SV21T1020743.Models.Common;
using SV21T1020743.Models.Partner;

namespace SV21T1020743.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các thao tác xử lý dữ liệu cho thực thể Shipper (Người giao hàng) trên cơ sở dữ liệu SQL Server.
    /// Kế thừa từ giao diện IGenericRepository.
    /// </summary>
    public class ShipperRepository : IGenericRepository<Shipper>
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo repository với chuỗi kết nối
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối đến CSDL SQL Server</param>
        public ShipperRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Thêm mới một người giao hàng vào bảng Shippers
        /// </summary>
        /// <param name="data">Dữ liệu người giao hàng cần bổ sung</param>
        /// <returns>Mã của người giao hàng vừa được bổ sung (ShipperID)</returns>
        public async Task<int> AddAsync(Shipper data)
        {
            int id = 0;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO Shippers (ShipperName, Phone)
                VALUES (@ShipperName, @Phone);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            id = await connection.ExecuteScalarAsync<int>(sql, data);
            return id;
        }

        /// <summary>
        /// Xóa người giao hàng dựa vào mã (id)
        /// </summary>
        /// <param name="id">Mã người giao hàng cần xóa</param>
        /// <returns>Trả về true nếu xóa thành công, ngược lại trả về false</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"DELETE FROM Shippers WHERE ShipperID = @id;";

            result = await connection.ExecuteAsync(sql, new { id }) > 0;
            return result;
        }

        /// <summary>
        /// Lấy thông tin của một người giao hàng theo mã (id)
        /// </summary>
        /// <param name="id">Mã của người giao hàng</param>
        /// <returns>Đối tượng Shipper hoặc null nếu không tồn tại dữ liệu</returns>
        public async Task<Shipper?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT * FROM Shippers WHERE ShipperID = @id;";

            var data = await connection.QueryFirstOrDefaultAsync<Shipper>(sql, new { id });
            return data;
        }

        /// <summary>
        /// Kiểm tra xem người giao hàng có đang được sử dụng ở các dữ liệu liên quan hay không (Ví dụ: Đơn hàng)
        /// </summary>
        /// <param name="id">Mã người giao hàng</param>
        /// <returns>Trả về true nếu đã có đơn hàng do người này giao, ngược lại false</returns>
        public async Task<bool> IsUsedAsync(int id)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                IF EXISTS(SELECT * FROM Orders WHERE ShipperID = @id)
                    SELECT 1
                ELSE
                    SELECT 0;";

            result = await connection.ExecuteScalarAsync<bool>(sql, new { id });
            return result;
        }

        /// <summary>
        /// Truy vấn, tìm kiếm và trả về danh sách người giao hàng dưới dạng phân trang
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm và phân trang (PaginationSearchInput)</param>
        /// <returns>Một PagedResult chứa danh sách các người giao hàng trên trang yêu cầu</returns>
        public async Task<PagedResult<Shipper>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            string searchValue = input.SearchValue ?? "";

            // Câu lệnh đếm tổng số dòng tìm được
            string sqlCount = @"
                SELECT COUNT(*) 
                FROM Shippers 
                WHERE (@SearchValue = N'') 
                   OR (ShipperName LIKE N'%' + @SearchValue + N'%') 
                   OR (Phone LIKE N'%' + @SearchValue + N'%');";

            int rowCount = await connection.ExecuteScalarAsync<int>(sqlCount, new { SearchValue = searchValue });

            string sqlList;

            // Xử lý phân trang
            if (input.PageSize > 0)
            {
                sqlList = @"
                    SELECT * FROM Shippers 
                    WHERE (@SearchValue = N'') 
                       OR (ShipperName LIKE N'%' + @SearchValue + N'%') 
                       OR (Phone LIKE N'%' + @SearchValue + N'%')
                    ORDER BY ShipperName
                    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";
            }
            else // Không phân trang khi PageSize = 0
            {
                sqlList = @"
                    SELECT * FROM Shippers 
                    WHERE (@SearchValue = N'') 
                       OR (ShipperName LIKE N'%' + @SearchValue + N'%') 
                       OR (Phone LIKE N'%' + @SearchValue + N'%')
                    ORDER BY ShipperName;";
            }

            var dataItems = await connection.QueryAsync<Shipper>(sqlList, new
            {
                SearchValue = searchValue,
                Offset = input.Offset,
                PageSize = input.PageSize
            });

            return new PagedResult<Shipper>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = dataItems.ToList()
            };
        }

        /// <summary>
        /// Cập nhật thông tin của một người giao hàng
        /// </summary>
        /// <param name="data">Dữ liệu người giao hàng mới cần cập nhật</param>
        /// <returns>Trả về true nếu cập nhật thành công, ngược lại trả về false</returns>
        public async Task<bool> UpdateAsync(Shipper data)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Shippers 
                SET ShipperName = @ShipperName, 
                    Phone = @Phone
                WHERE ShipperID = @ShipperID;";

            result = await connection.ExecuteAsync(sql, data) > 0;
            return result;
        }
    }
}