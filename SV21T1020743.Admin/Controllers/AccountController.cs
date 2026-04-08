using LiteCommerce.Admin;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV21T1020743.Models.Security;
using System.Security.Claims;
using System.Threading.Tasks;
using SV21T1020743.BusinessLayers;


namespace SV21T1020743.Admin.Controllers
{
    /// <summary>
    /// Các chức năng liên quan đến tài khoản và xác thực
    /// </summary>
    [Authorize]
    public class AccountController : Controller
    {
        /// <summary>
        /// Hiển thị trang đăng nhập
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            //User.GetUserData();
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string username, string password)
        {
            ViewBag.Username = username;
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập tên và mật khẩu");
                return View();
            }

            string hashedPassword = CryptHelper.HashMD5(password);

            //TODO: Lấy thông tin tài khoản dựa vào tên đăng nhập và mật khẩu
            //var userAccount = await SecurityDataService.AuthenticateEmployeeAsync(username, hashedPassword);

            // Giả lập tạm (bỏ và thay bởi lệnh phía trên)
            var userAccount = new UserAccount()
            {
                UserId = "1",
                UserName = username,
                DisplayName = "Nguyễn Thị Thảo Mai",
                Email = username,
                Photo = "nophoto.png",
                RoleNames = $"{WebUserRoles.Administrator}, {WebUserRoles.DataManager}" //"admin, datamanager"
            };

            if (userAccount == null)
            {
                ModelState.AddModelError("Error", "Thông tin đăng nhập không hợp lệ");
                return View();
            }

            // Thông tin đăng nhập hợp lệ


            // Chuẩn bị thông tin mà sẽ ghi lên "giấy chứng nhận"
            var userData = new WebUserData()
            {
                UserId = userAccount.UserId,
                UserName = userAccount.UserName,
                DisplayName = userAccount.DisplayName,
                Email = userAccount.Email,
                Photo = userAccount.Photo,
                Roles = userAccount.RoleNames.Split(',').ToList()
            };

            // Tạo ra giấy chứng nhận (ClaimPrincipal)
            var principal = userData.CreatePrincipal();

            // Trao giấy chứng nhận cho phía client
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            return RedirectToAction("Index", "Home");

        }
        /// <summary>
        /// Đăng xuất
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync();
            return RedirectToAction("Login");
        }



        /// <summary>
        /// Thay đổi mật khẩu
        /// </summary>
        /// <returns></returns>
        /// <summary>
        /// Thay đổi mật khẩu
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            // 1. Kiểm tra nếu nhập thiếu
            if (string.IsNullOrWhiteSpace(oldPassword) || string.IsNullOrWhiteSpace(newPassword))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ thông tin mật khẩu!");
                return View();
            }

            // 2. Kiểm tra khớp mật khẩu mới
            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("Error", "Xác nhận mật khẩu mới không khớp!");
                return View();
            }

            // 3. Giả lập hoặc gọi thẳng lớp có sẵn (Không dùng DAL nếu bạn thấy khó)
            // Tôi giả sử bạn muốn hiện thông báo THÀNH CÔNG để xem giao diện trước:
            bool result = true; // Bạn tạm thời để true để test thông báo hiện lên đẹp không nhé

            if (result)
            {
                ViewBag.Message = "Đổi mật khẩu thành công rồi nhé!";
                return View();
            }
            else
            {
                ModelState.AddModelError("Error", "Có lỗi xảy ra, vui lòng thử lại.");
                return View();
            }
        }

        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}