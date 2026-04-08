using Microsoft.AspNetCore.Mvc;
using SV21T1020743.Models.Catalog;
using SV21T1020743.BusinessLayers;
using SV21T1020743.Models.Common;
using Microsoft.AspNetCore.Authorization;

namespace SV21T1020743.Admin.Controllers
{
    /// <summary>
    /// Các chức năng liên quan đến loại hàng
    /// </summary>
    [Authorize]
    public class CategoryController : Controller
    {
        private const string CATEGORY_SEARCH = "CategorySearchInput";

        /// <summary>
        /// Hiển thị form tìm kiếm với điều kiện được khôi phục từ session
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(CATEGORY_SEARCH);
            if (input == null)
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };
            return View(input);
        }

        /// <summary>
        /// Tìm kiếm và trả về kết quả dạng partial (không có layout)
        /// </summary>
        /// <param name="input">Điều kiện tìm kiếm và phân trang</param>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await CatalogDataService.ListCategoriesAsync(input);
            ApplicationContext.SetSessionData(CATEGORY_SEARCH, input);
            return View(result);
        }

        /// <summary>
        /// Bổ sung loại hàng mới
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung loại hàng";
            var model = new Category()
            {
                CategoryID = 0
            };
            return View("Edit", model);
        }

        /// <summary>
        /// Cập nhật thông tin loại hàng
        /// </summary>
        /// <param name="id">Mã loại hàng cần cập nhật</param>
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin loại hàng";
            var model = await CatalogDataService.GetCategoryAsync(id);
            if (model == null) return RedirectToAction("Index");

            return View(model);
        }

        /// <summary>
        /// Lưu thông tin loại hàng (thêm mới hoặc cập nhật)
        /// </summary>
        /// <param name="data">Dữ liệu loại hàng</param>
        [HttpPost]
        public async Task<IActionResult> SaveData(Category data)
        {
            try
            {
                ViewBag.Title = data.CategoryID == 0 ? "Bổ sung loại hàng" : "Cập nhật thông tin loại hàng";

                // Validation
                if (string.IsNullOrWhiteSpace(data.CategoryName))
                    ModelState.AddModelError(nameof(data.CategoryName), "Vui lòng nhập tên loại hàng");

                if (!ModelState.IsValid)
                    return View("Edit", data);

                // Pre-process
                if (string.IsNullOrEmpty(data.Description)) data.Description = "";

                // Save
                if (data.CategoryID == 0)
                {
                    await CatalogDataService.AddCategoryAsync(data);
                }
                else
                {
                    await CatalogDataService.UpdateCategoryAsync(data);
                }

                return RedirectToAction("Index");
            }
            catch
            {
                ModelState.AddModelError("Error", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Xóa loại hàng (hiển thị trang xác nhận xóa)
        /// </summary>
        /// <param name="id">Mã loại hàng cần xóa</param>
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var model = await CatalogDataService.GetCategoryAsync(id);
            if (model == null) return RedirectToAction("Index");

            ViewBag.CanDelete = !await CatalogDataService.IsUsedCategoryAsync(id);
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, string dummy = "")
        {
            await CatalogDataService.DeleteCategoryAsync(id);
            return RedirectToAction("Index");
        }
    }
}
