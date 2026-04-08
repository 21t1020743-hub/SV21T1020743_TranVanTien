using Microsoft.AspNetCore.Mvc;
using SV21T1020743.Models.Partner;
using SV21T1020743.BusinessLayers;
using SV21T1020743.Models.Common;
using Microsoft.AspNetCore.Authorization;

namespace SV21T1020743.Admin.Controllers
{
    /// <summary>
    /// Các chức năng liên quan đến nhà cung cấp
    /// </summary>
    [Authorize]
    public class SupplierController : Controller
    {
        /// <summary>
        /// Tên biến session lưu điều kiện tìm kiếm nhà cung cấp
        /// </summary>
        private const string SUPPLIER_SEARCH = "SupplierSearchInput";

        /// <summary>
        /// Hiển thị form tìm kiếm với điều kiện được khôi phục từ session
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(SUPPLIER_SEARCH);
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
            var result = await PartnerDataService.ListSuppliersAsync(input);
            ApplicationContext.SetSessionData(SUPPLIER_SEARCH, input);
            return View(result);
        }

        /// <summary>
        /// Bổ sung nhà cung cấp mới
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nhà cung cấp";
            var model = new Supplier()
            {
                SupplierID = 0
            };
            return View("Edit", model);
        }

        /// <summary>
        /// Cập nhật thông tin nhà cung cấp
        /// </summary>
        /// <param name="id">Mã nhà cung cấp cần cập nhật</param>
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin nhà cung cấp";
            var model = await PartnerDataService.GetSupplierAsync(id);
            if (model == null) return RedirectToAction("Index");

            return View(model);
        }

        /// <summary>
        /// Lưu thông tin nhà cung cấp (thêm mới hoặc cập nhật)
        /// </summary>
        /// <param name="data">Dữ liệu nhà cung cấp</param>
        [HttpPost]
        public async Task<IActionResult> SaveData(Supplier data)
        {
            try
            {
                ViewBag.Title = data.SupplierID == 0 ? "Bổ sung nhà cung cấp" : "Cập nhật thông tin nhà cung cấp";

                // Validation
                if (string.IsNullOrWhiteSpace(data.SupplierName))
                    ModelState.AddModelError(nameof(data.SupplierName), "Vui lòng nhập tên nhà cung cấp");

                if (string.IsNullOrWhiteSpace(data.ContactName))
                    ModelState.AddModelError(nameof(data.ContactName), "Vui lòng nhập tên giao dịch");

                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Vui lòng nhập email nhà cung cấp");

                if (!ModelState.IsValid)
                    return View("Edit", data);

                // Pre-process
                if (string.IsNullOrEmpty(data.Province)) data.Province = "";
                if (string.IsNullOrEmpty(data.Address)) data.Address = "";
                if (string.IsNullOrEmpty(data.Phone)) data.Phone = "";

                // Save
                if (data.SupplierID == 0)
                {
                    await PartnerDataService.AddSupplierAsync(data);
                }
                else
                {
                    await PartnerDataService.UpdateSupplierAsync(data);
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
        /// Xóa nhà cung cấp (hiển thị trang xác nhận xóa)
        /// </summary>
        /// <param name="id">Mã nhà cung cấp cần xóa</param>
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var model = await PartnerDataService.GetSupplierAsync(id);
            if (model == null) return RedirectToAction("Index");

            ViewBag.CanDelete = !await PartnerDataService.IsUsedSupplierAsync(id);
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, string dummy = "")
        {
            await PartnerDataService.DeleteSupplierAsync(id);
            return RedirectToAction("Index");
        }
    }
}
