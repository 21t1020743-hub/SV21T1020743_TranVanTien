using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SV21T1020743.BusinessLayers
{
    /// <summary>
    /// lớp lưu trữ các thông tin cấu hình sử dụng trong Business Layer
    /// </summary>
    public class Configuration
    {
        private static string _connectionString = "";
        /// <summary>
        ///hàm có chức năng khởi tạo cấu hình cho Business Layer 
        ///(hàm này phải được gọi trước khi chạy ứng dụng)
        /// </summary>
        /// <param name="connectionString"></param>
        public static void Initialize(string connectionString)
        {
            _connectionString = connectionString;
        }
        /// <summary>
        /// lấy chuỗi tham số kết nối đến cơ sở dữ liệu
        /// (ConnectionString)
        /// </summary>
        public static string ConnectionString => _connectionString;
    }
}
