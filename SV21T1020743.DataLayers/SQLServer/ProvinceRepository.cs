using Dapper;
using Microsoft.Data.SqlClient;
using SV21T1020743.DataLayers.Interfaces;
using SV21T1020743.Models.DataDictionary;

namespace SV21T1020743.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các thao tác xử lý dữ liệu cho từ điển dữ liệu Tỉnh/Thành phố trên cơ sở dữ liệu SQL Server.
    /// Kế thừa từ giao diện IDataDictionaryRepository.
    /// </summary>
    public class ProvinceRepository : IDataDictionaryRepository<Province>
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo repository với chuỗi kết nối
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối đến CSDL SQL Server</param>
        public ProvinceRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Lấy danh sách tất cả các tỉnh/thành phố có trong CSDL
        /// </summary>
        /// <returns>Danh sách các đối tượng Province</returns>
        public async Task<List<Province>> ListAsync()
        {
            using var connection = new SqlConnection(_connectionString);
            // Sắp xếp theo thứ tự bảng chữ cái để hiển thị đẹp hơn trên giao diện
            string sql = @"SELECT ProvinceName FROM Provinces ORDER BY ProvinceName;";

            var data = await connection.QueryAsync<Province>(sql);
            return data.ToList();
        }
    }
}