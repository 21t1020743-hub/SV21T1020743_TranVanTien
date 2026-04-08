using Microsoft.AspNetCore.Mvc;
using SV21T1020743.Models.Partner;
using SV21T1020743.BusinessLayers;
using SV21T1020743.Models.Common;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;

namespace SV21T1020743.Admin.Controllers
{
    /// <summary>
    /// Các chức năng liên quan đến khách hàng
    /// </summary>
    [Authorize]
    public class CustomerController : Controller
    {
        // private const int PAGESIZE = 5;
        /// <summary>
        /// Tên của biến dùng để lưu điều kiện tìm kiếm khách hàng trong session
        /// </summary>
        private const string CUSTOMER_SEARCH = "CustomerSearchInput";
        /// <summary>
        /// Nhập đầu vào tìm kiếm. Hiển thị form tìm kiếm với điều kiện được khôi phục từ session
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index(int page = 1, string searchValue = "")
        {
            // 1. Lấy dữ liệu cũ từ Session (nếu có)
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(CUSTOMER_SEARCH);

            // 2. KIỂM TRA NGỮ CẢNH:
            // Nếu người dùng click vào Menu (không có tham số trên URL) 
            // và Session đang có dữ liệu cũ thì mới khôi phục.
            if (!Request.Query.ContainsKey("page") && !Request.Query.ContainsKey("searchValue") && input != null)
            {
                // Giữ nguyên input từ session để hiển thị lại
            }
            else
            {
                // Nếu người dùng bấm nút Tìm kiếm (kể cả ô trống), hoặc bấm số trang
                // thì phải tạo mới hoàn toàn theo những gì người dùng vừa thao tác
                input = new PaginationSearchInput()
                {
                    Page = page,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = searchValue ?? ""
                };
            }

            // 3. Cập nhật lại Session theo trạng thái mới nhất này
            ApplicationContext.SetSessionData(CUSTOMER_SEARCH, input);

            // 4. Lấy dữ liệu và hiển thị
            var result = await PartnerDataService.ListCustomersAsync(input);
            ViewBag.SearchValue = input.SearchValue;

            return View(result);
        }
        /// <summary>
        /// Tìm kiếm và trả về kết quả dạng partial (không có layout)
        /// </summary>
        /// <param name="input">Điều kiện tìm kiếm và phân trang</param>
        /// <returns></returns>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await PartnerDataService.ListCustomersAsync(input);
            ApplicationContext.SetSessionData(CUSTOMER_SEARCH, input);
            return PartialView(result);
        }

        /// <summary>
        /// Bổ sung khách hàng mới
        /// </summary>
        /// <returns></returns>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung khách hàng";
            var model = new Customer()
            {
                CustomerID = 0
            };
            return View("Edit", model);
        }

        /// <summary>
        /// Cập nhật thông tin khách hàng
        /// </summary>
        /// <param name="id">Mã khách hàng cần cập nhật</param>
        /// <returns></returns>
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin khách hàng";
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }

        /// <summary>
        /// Lưu thông tin khách hàng (thêm mới hoặc cập nhật)
        /// </summary>
        /// <param name="data">Dữ liệu khách hàng</param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> SaveData(Customer data)
        {
            try
            {
                ViewBag.Title = data.CustomerID == 0 ? "Bổ sung khách hàng" : "Cập nhật thông tin khách hàng";

                //Kiểm tra tính hợp lệ của dữ liệu đầu vào

                //Sử dụng ModelState để lưu các tình huống(thông báo) lỗi và gửi thông báo lỗi cho View
                //Giả thiết: chỉ cần nhập tên, email và tỉnh thành 
                if (string.IsNullOrWhiteSpace(data.CustomerName))
                    ModelState.AddModelError(nameof(data.CustomerName), "Vui lòng nhập tên khách hàng");

                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Email không được để trống");
                else if (!await PartnerDataService.ValidatelCustomerEmailAsync(data.Email, data.CustomerID))
                    ModelState.AddModelError(nameof(data.Email), "Email đã được sử dụng");

                if (string.IsNullOrEmpty(data.Province))
                    ModelState.AddModelError(nameof(data.Province), "Vui lòng chọn tỉnh/thành");

                //(Tùy chọn) Hiệu chỉnh dữ liệu theo qui tắc của phần mềm
                if (string.IsNullOrWhiteSpace(data.ContactName)) data.ContactName = data.CustomerName;
                if (string.IsNullOrEmpty(data.Phone)) data.Phone = "";
                if (string.IsNullOrEmpty(data.Address)) data.Address = "";

                if (!ModelState.IsValid)
                    return View("Edit", data);

                //Lưu vào CSDL
                if (data.CustomerID == 0)
                    await PartnerDataService.AddCustomerAsync(data);
                else
                    await PartnerDataService.UpdateCustomerAsync(data);

                return RedirectToAction("Index");

            }
            catch (Exception ex) // Thêm biến ex để biết lỗi gì
            {
                // Thay vì ghi thông báo "hệ thống bận", hãy hiện lỗi thật để debug
                ModelState.AddModelError("Error", "Lỗi CSDL: " + ex.Message);
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Xóa khách hàng (hiển thị trang xác nhận xóa)
        /// </summary>
        /// <param name="id">Mã khách hàng cần xóa</param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            //GET
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.CanDelete = !await PartnerDataService.IsUsedCustomerAsync(id);

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, string dummy = "")
        {
            await PartnerDataService.DeleteCustomerAsync(id);
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Thay đổi mật khẩu khách hàng
        /// </summary>
        /// <param name="id">Mã khách hàng</param>
        /// <returns></returns>
        public IActionResult ChangePassword(int id)
        {
            ViewBag.CustomerID = id;
            return View();
        }
    }
}