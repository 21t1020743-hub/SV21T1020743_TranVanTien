using Dapper;
using Microsoft.Data.SqlClient;
using SV21T1020743.DataLayers.Interfaces;
using SV21T1020743.Models.Security;

namespace SV21T1020743.DataLayers.SQLServer
{
    /// <summary>
    /// Xử lý dữ liệu tài khoản của Khách hàng
    /// </summary>
    public class CustomerAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        public CustomerAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                SELECT 
                    CAST(CustomerID AS NVARCHAR(50)) AS UserId,
                    Email AS UserName,
                    CustomerName AS DisplayName,
                    Email AS Email,
                    '' AS Photo, -- Khách hàng không có ảnh đại diện trong CSDL
                    '' AS RoleNames
                FROM Customers
                WHERE Email = @userName AND Password = @password AND (IsLocked = 0 OR IsLocked IS NULL);";

            var account = await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { userName, password });
            return account;
        }

        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Customers 
                SET Password = @password 
                WHERE Email = @userName;";

            result = await connection.ExecuteAsync(sql, new { userName, password }) > 0;
            return result;
        }
    }
}