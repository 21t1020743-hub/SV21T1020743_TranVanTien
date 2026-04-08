using Dapper;
using Microsoft.Data.SqlClient;
using SV21T1020743.DataLayers.Interfaces;
using SV21T1020743.Models.Common;
using SV21T1020743.Models.HR;

namespace SV21T1020743.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các thao tác xử lý dữ liệu cho thực thể Employee (Nhân viên) trên cơ sở dữ liệu SQL Server.
    /// Kế thừa từ giao diện IEmployeeRepository.
    /// </summary>
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo repository với chuỗi kết nối
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối đến CSDL SQL Server</param>
        public EmployeeRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Thêm mới một nhân viên vào bảng Employees
        /// </summary>
        /// <param name="data">Dữ liệu nhân viên cần bổ sung</param>
        /// <returns>Mã của nhân viên vừa được bổ sung (EmployeeID)</returns>
        public async Task<int> AddAsync(Employee data)
        {
            int id = 0;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO Employees (FullName, BirthDate, Address, Phone, Email, Photo, IsWorking)
                VALUES (@FullName, @BirthDate, @Address, @Phone, @Email, @Photo, @IsWorking);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            id = await connection.ExecuteScalarAsync<int>(sql, data);
            return id;
        }

        /// <summary>
        /// Xóa nhân viên dựa vào mã (id)
        /// </summary>
        /// <param name="id">Mã nhân viên cần xóa</param>
        /// <returns>Trả về true nếu xóa thành công, ngược lại trả về false</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"DELETE FROM Employees WHERE EmployeeID = @id;";

            result = await connection.ExecuteAsync(sql, new { id }) > 0;
            return result;
        }

        /// <summary>
        /// Lấy thông tin của một nhân viên theo mã (id)
        /// </summary>
        /// <param name="id">Mã của nhân viên</param>
        /// <returns>Đối tượng Employee hoặc null nếu không tồn tại dữ liệu</returns>
        public async Task<Employee?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT * FROM Employees WHERE EmployeeID = @id;";

            var data = await connection.QueryFirstOrDefaultAsync<Employee>(sql, new { id });
            return data;
        }

        /// <summary>
        /// Kiểm tra xem nhân viên có đang được sử dụng ở các dữ liệu liên quan hay không (Ví dụ: Đơn hàng)
        /// </summary>
        /// <param name="id">Mã nhân viên</param>
        /// <returns>Trả về true nếu nhân viên đã lập đơn đặt hàng, ngược lại false</returns>
        public async Task<bool> IsUsedAsync(int id)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            // Kiểm tra xem nhân viên đã từng phụ trách đơn hàng nào chưa
            string sql = @"
                IF EXISTS(SELECT * FROM Orders WHERE EmployeeID = @id)
                    SELECT 1
                ELSE
                    SELECT 0;";

            result = await connection.ExecuteScalarAsync<bool>(sql, new { id });
            return result;
        }

        /// <summary>
        /// Truy vấn, tìm kiếm và trả về danh sách nhân viên dưới dạng phân trang
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm và phân trang (PaginationSearchInput)</param>
        /// <returns>Một PagedResult chứa danh sách các nhân viên trên trang yêu cầu</returns>
        public async Task<PagedResult<Employee>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            string searchValue = input.SearchValue ?? "";

            // Câu lệnh đếm tổng số dòng tìm được
            string sqlCount = @"
                SELECT COUNT(*) 
                FROM Employees 
                WHERE (@SearchValue = N'') 
                   OR (FullName LIKE N'%' + @SearchValue + N'%') 
                   OR (Email LIKE N'%' + @SearchValue + N'%')
                   OR (Phone LIKE N'%' + @SearchValue + N'%');";

            int rowCount = await connection.ExecuteScalarAsync<int>(sqlCount, new { SearchValue = searchValue });

            string sqlList;

            // Xử lý phân trang
            if (input.PageSize > 0)
            {
                sqlList = @"
                    SELECT * FROM Employees 
                    WHERE (@SearchValue = N'') 
                       OR (FullName LIKE N'%' + @SearchValue + N'%') 
                       OR (Email LIKE N'%' + @SearchValue + N'%')
                       OR (Phone LIKE N'%' + @SearchValue + N'%')
                    ORDER BY FullName
                    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";
            }
            else // Không phân trang khi PageSize = 0
            {
                sqlList = @"
                    SELECT * FROM Employees 
                    WHERE (@SearchValue = N'') 
                       OR (FullName LIKE N'%' + @SearchValue + N'%') 
                       OR (Email LIKE N'%' + @SearchValue + N'%')
                       OR (Phone LIKE N'%' + @SearchValue + N'%')
                    ORDER BY FullName;";
            }

            var dataItems = await connection.QueryAsync<Employee>(sqlList, new
            {
                SearchValue = searchValue,
                Offset = input.Offset,
                PageSize = input.PageSize
            });

            return new PagedResult<Employee>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = dataItems.ToList()
            };
        }

        /// <summary>
        /// Cập nhật thông tin của một nhân viên
        /// </summary>
        /// <param name="data">Dữ liệu nhân viên mới cần cập nhật</param>
        /// <returns>Trả về true nếu cập nhật thành công, ngược lại trả về false</returns>
        public async Task<bool> UpdateAsync(Employee data)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Employees 
                SET FullName = @FullName, 
                    BirthDate = @BirthDate, 
                    Address = @Address, 
                    Phone = @Phone, 
                    Email = @Email, 
                    Photo = @Photo, 
                    IsWorking = @IsWorking
                WHERE EmployeeID = @EmployeeID;";

            result = await connection.ExecuteAsync(sql, data) > 0;
            return result;
        }

        /// <summary>
        /// Kiểm tra xem một địa chỉ email có hợp lệ hay không (không bị trùng lặp).
        /// </summary>
        /// <param name="email">Email cần kiểm tra</param>
        /// <param name="id">Mã nhân viên. Bằng 0 nếu thêm mới, khác 0 nếu cập nhật.</param>
        /// <returns>Trả về true nếu email hợp lệ (chưa được sử dụng bởi người khác), false nếu đã tồn tại.</returns>
        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                SELECT COUNT(*) 
                FROM Employees 
                WHERE Email = @Email AND EmployeeID <> @Id;";

            int count = await connection.ExecuteScalarAsync<int>(sql, new { Email = email, Id = id });

            // Hợp lệ nếu không có nhân viên nào khác đang dùng email này
            return count == 0;
        }
    }
}