using Microsoft.AspNetCore.Mvc;
using SV21T1020743.Shop.Models;
using System.Diagnostics;
using SV21T1020743.BusinessLayers; 
using SV21T1020743.Models.Catalog; 

namespace SV21T1020743.Shop.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Trang chủ hiển thị danh sách sản phẩm (Mục 4)
        /// </summary>
        /// <param name="page">Trang hiện tại</param>
        /// <param name="searchValue">Giá trị tìm kiếm</param>
        /// <param name="categoryId">Lọc theo loại hàng</param>
        public async Task<IActionResult> Index(int page = 1, string searchValue = "", int categoryId = 0, decimal minPrice = 0, decimal maxPrice = 0)
        {
            try
            {
                int pageSize = 12;
                var input = new ProductSearchInput()
                {
                    Page = page,
                    PageSize = pageSize,
                    SearchValue = searchValue ?? "",
                    CategoryID = categoryId
                };

                var result = await CatalogDataService.ListProductsAsync(input);

                // Lấy danh sách sản phẩm từ kết quả trả về
                var products = result.DataItems ?? new List<SV21T1020743.Models.Catalog.Product>();

                // Lọc thủ công theo giá (Mục 4: Khoảng giá)
                if (minPrice > 0)
                {
                    products = products.Where(p => p.Price >= minPrice).ToList();
                }
                if (maxPrice > 0)
                {
                    products = products.Where(p => p.Price <= maxPrice).ToList();
                }

                // Truyền dữ liệu ra View để hiển thị lại trên Form
                ViewBag.SearchValue = searchValue;
                ViewBag.CategoryID = categoryId;
                ViewBag.MinPrice = minPrice;
                ViewBag.MaxPrice = maxPrice;

                // Lấy danh sách loại hàng để đổ vào Menu trái
                var categoriesResult = await CatalogDataService.ListCategoriesAsync(new SV21T1020743.Models.Common.PaginationSearchInput { Page = 1, PageSize = 100 });
                ViewBag.Categories = categoriesResult.DataItems;

                // QUAN TRỌNG: Dòng này phải nằm cuối cùng của hàm để luôn trả về kết quả
                return View(products);
            }
            catch (Exception ex)
            {
                // Nếu có lỗi xảy ra, trả về danh sách trống để không bị văng ứng dụng
                _logger.LogError(ex.Message);
                return View(new List<SV21T1020743.Models.Catalog.Product>());
            }
        }
        // Chức năng 2: Xem chi tiết sản phẩm
        public async Task<IActionResult> Detail(int id)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction("Index");
            // Lệnh này sẽ tìm file /Views/Home/Detail.cshtml
            return View(product);
        }
        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}