using Dapper;
using Microsoft.Data.SqlClient;
using SV21T1020743.DataLayers.Interfaces;
using SV21T1020743.Models.Security;

namespace SV21T1020743.DataLayers.SQLServer
{
    /// <summary>
    /// Xử lý dữ liệu tài khoản của Nhân viên
    /// </summary>
    public class EmployeeAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        public EmployeeAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                SELECT 
                    CAST(EmployeeID AS NVARCHAR(50)) AS UserId,
                    Email AS UserName,
                    FullName AS DisplayName,
                    Email AS Email,
                    Photo AS Photo,
                    '' AS RoleNames -- Nếu có bảng phân quyền, bạn có thể JOIN để lấy RoleNames ở đây
                FROM Employees
                WHERE Email = @userName AND Password = @password AND IsWorking = 1;";

            var account = await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { userName, password });
            return account;
        }

        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Employees 
                SET Password = @password 
                WHERE Email = @userName;";

            result = await connection.ExecuteAsync(sql, new { userName, password }) > 0;
            return result;
        }
    }
}