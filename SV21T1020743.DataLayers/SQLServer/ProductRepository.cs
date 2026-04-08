using Dapper;
using Microsoft.Data.SqlClient;
using SV21T1020743.DataLayers.Interfaces;
using SV21T1020743.Models.Catalog;
using SV21T1020743.Models.Common;

namespace SV21T1020743.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các thao tác xử lý dữ liệu cho đối tượng Mặt hàng (Product), Thuộc tính và Ảnh mặt hàng trên SQL Server.
    /// Kế thừa từ giao diện IProductRepository.
    /// </summary>
    public class ProductRepository : IProductRepository
    {
        private readonly string _connectionString;

        public ProductRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        #region Xử lý dữ liệu Mặt hàng (Product)

        public async Task<int> AddAsync(Product data)
        {
            int id = 0;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO Products (ProductName, ProductDescription, SupplierID, CategoryID, Unit, Price, Photo, IsSelling)
                VALUES (@ProductName, @ProductDescription, @SupplierID, @CategoryID, @Unit, @Price, @Photo, @IsSelling);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            id = await connection.ExecuteScalarAsync<int>(sql, data);
            return id;
        }

        public async Task<bool> DeleteAsync(int productID)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);

            // Xóa ảnh và thuộc tính của mặt hàng trước khi xóa mặt hàng để tránh lỗi ràng buộc khóa ngoại
            string sql = @"
                DELETE FROM ProductPhotos WHERE ProductID = @productID;
                DELETE FROM ProductAttributes WHERE ProductID = @productID;
                DELETE FROM Products WHERE ProductID = @productID;";

            result = await connection.ExecuteAsync(sql, new { productID }) > 0;
            return result;
        }

        public async Task<Product?> GetAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT * FROM Products WHERE ProductID = @productID;";

            var data = await connection.QueryFirstOrDefaultAsync<Product>(sql, new { productID });
            return data;
        }

        public async Task<bool> IsUsedAsync(int productID)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            // Kiểm tra xem mặt hàng đã có trong chi tiết đơn hàng (OrderDetails) chưa
            string sql = @"
                IF EXISTS(SELECT * FROM OrderDetails WHERE ProductID = @productID)
                    SELECT 1
                ELSE
                    SELECT 0;";

            result = await connection.ExecuteScalarAsync<bool>(sql, new { productID });
            return result;
        }

        public async Task<PagedResult<Product>> ListAsync(ProductSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            string searchValue = input.SearchValue ?? "";

            // Xây dựng điều kiện lọc chung
            string filterCondition = @"
                (@SearchValue = N'' OR ProductName LIKE N'%' + @SearchValue + N'%')
                AND (@CategoryID = 0 OR CategoryID = @CategoryID)
                AND (@SupplierID = 0 OR SupplierID = @SupplierID)
                AND (@MinPrice = 0 OR Price >= @MinPrice)
                AND (@MaxPrice = 0 OR Price <= @MaxPrice)";

            // Đếm tổng số dòng
            string sqlCount = $"SELECT COUNT(*) FROM Products WHERE {filterCondition}";

            int rowCount = await connection.ExecuteScalarAsync<int>(sqlCount, new
            {
                SearchValue = searchValue,
                CategoryID = input.CategoryID,
                SupplierID = input.SupplierID,
                MinPrice = input.MinPrice,
                MaxPrice = input.MaxPrice
            });

            string sqlList;

            // Lấy dữ liệu phân trang
            if (input.PageSize > 0)
            {
                sqlList = $@"
                    SELECT * FROM Products 
                    WHERE {filterCondition}
                    ORDER BY ProductName
                    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";
            }
            else
            {
                sqlList = $@"
                    SELECT * FROM Products 
                    WHERE {filterCondition}
                    ORDER BY ProductName;";
            }

            var dataItems = await connection.QueryAsync<Product>(sqlList, new
            {
                SearchValue = searchValue,
                CategoryID = input.CategoryID,
                SupplierID = input.SupplierID,
                MinPrice = input.MinPrice,
                MaxPrice = input.MaxPrice,
                Offset = input.Offset,
                PageSize = input.PageSize
            });

            return new PagedResult<Product>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = dataItems.ToList()
            };
        }

        public async Task<bool> UpdateAsync(Product data)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Products 
                SET ProductName = @ProductName, 
                    ProductDescription = @ProductDescription, 
                    SupplierID = @SupplierID, 
                    CategoryID = @CategoryID, 
                    Unit = @Unit, 
                    Price = @Price, 
                    Photo = @Photo, 
                    IsSelling = @IsSelling
                WHERE ProductID = @ProductID;";

            result = await connection.ExecuteAsync(sql, data) > 0;
            return result;
        }

        #endregion

        #region Xử lý dữ liệu Thuộc tính mặt hàng (ProductAttribute)

        public async Task<long> AddAttributeAsync(ProductAttribute data)
        {
            long id = 0;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO ProductAttributes (ProductID, AttributeName, AttributeValue, DisplayOrder)
                VALUES (@ProductID, @AttributeName, @AttributeValue, @DisplayOrder);
                SELECT CAST(SCOPE_IDENTITY() AS BIGINT);";

            id = await connection.ExecuteScalarAsync<long>(sql, data);
            return id;
        }

        public async Task<bool> DeleteAttributeAsync(long attributeID)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"DELETE FROM ProductAttributes WHERE AttributeID = @attributeID;";

            result = await connection.ExecuteAsync(sql, new { attributeID }) > 0;
            return result;
        }

        public async Task<ProductAttribute?> GetAttributeAsync(long attributeID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT * FROM ProductAttributes WHERE AttributeID = @attributeID;";

            var data = await connection.QueryFirstOrDefaultAsync<ProductAttribute>(sql, new { attributeID });
            return data;
        }

        public async Task<List<ProductAttribute>> ListAttributesAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT * FROM ProductAttributes WHERE ProductID = @productID ORDER BY DisplayOrder;";

            var data = await connection.QueryAsync<ProductAttribute>(sql, new { productID });
            return data.ToList();
        }

        public async Task<bool> UpdateAttributeAsync(ProductAttribute data)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE ProductAttributes 
                SET ProductID = @ProductID,
                    AttributeName = @AttributeName, 
                    AttributeValue = @AttributeValue, 
                    DisplayOrder = @DisplayOrder
                WHERE AttributeID = @AttributeID;";

            result = await connection.ExecuteAsync(sql, data) > 0;
            return result;
        }

        #endregion

        #region Xử lý dữ liệu Ảnh mặt hàng (ProductPhoto)

        public async Task<long> AddPhotoAsync(ProductPhoto data)
        {
            long id = 0;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO ProductPhotos (ProductID, Photo, Description, DisplayOrder, IsHidden)
                VALUES (@ProductID, @Photo, @Description, @DisplayOrder, @IsHidden);
                SELECT CAST(SCOPE_IDENTITY() AS BIGINT);";

            id = await connection.ExecuteScalarAsync<long>(sql, data);
            return id;
        }

        public async Task<bool> DeletePhotoAsync(long photoID)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"DELETE FROM ProductPhotos WHERE PhotoID = @photoID;";

            result = await connection.ExecuteAsync(sql, new { photoID }) > 0;
            return result;
        }

        public async Task<ProductPhoto?> GetPhotoAsync(long photoID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT * FROM ProductPhotos WHERE PhotoID = @photoID;";

            var data = await connection.QueryFirstOrDefaultAsync<ProductPhoto>(sql, new { photoID });
            return data;
        }

        public async Task<List<ProductPhoto>> ListPhotosAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT * FROM ProductPhotos WHERE ProductID = @productID ORDER BY DisplayOrder;";

            var data = await connection.QueryAsync<ProductPhoto>(sql, new { productID });
            return data.ToList();
        }

        public async Task<bool> UpdatePhotoAsync(ProductPhoto data)
        {
            bool result = false;
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE ProductPhotos 
                SET ProductID = @ProductID,
                    Photo = @Photo, 
                    Description = @Description, 
                    DisplayOrder = @DisplayOrder, 
                    IsHidden = @IsHidden
                WHERE PhotoID = @PhotoID;";

            result = await connection.ExecuteAsync(sql, data) > 0;
            return result;
        }

        #endregion
    }
}