using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;

namespace SV21T1020743.Shop.Controllers
{
    public class Customer
    {
        public string Email { get; set; }
        public string Password { get; set; }
        public string Name { get; set; }
        public string Phone { get; set; }
        public string Address { get; set; }
    }

    public static class DatabaseFake
    {
        public static List<Customer> Customers = new List<Customer>();
    }

    public class AccountController : Controller
    {
        [HttpGet]
        public IActionResult Login() => View();

        [HttpPost]
        public IActionResult Login(string email, string password)
        {
            var user = DatabaseFake.Customers.FirstOrDefault(x => x.Email == email && x.Password == password);
            if (user != null)
            {
                HttpContext.Session.SetString("UserEmail", user.Email);
                HttpContext.Session.SetString("UserName", user.Name);
                return RedirectToAction("Index", "Home");
            }
            ModelState.AddModelError("", "Email hoặc mật khẩu không chính xác");
            return View();
        }

        [HttpGet]
        public IActionResult Register() => View();

        [HttpPost]
        public IActionResult Register(Customer model)
        {
            if (DatabaseFake.Customers.Any(x => x.Email == model.Email))
            {
                ModelState.AddModelError("", "Email này đã được đăng ký!");
                return View(model);
            }
            DatabaseFake.Customers.Add(model);
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult Profile()
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email)) return RedirectToAction("Login");
            var user = DatabaseFake.Customers.FirstOrDefault(x => x.Email == email);
            return View(user);
        }

        [HttpPost]
        public IActionResult Profile(Customer model, string oldPassword, string newPassword)
        {
            var user = DatabaseFake.Customers.FirstOrDefault(x => x.Email == model.Email);
            if (user != null)
            {
                user.Name = model.Name;
                user.Phone = model.Phone;
                user.Address = model.Address;

                // Logic đổi mật khẩu
                if (!string.IsNullOrEmpty(newPassword))
                {
                    if (user.Password == oldPassword)
                    {
                        user.Password = newPassword;
                        ViewBag.Message = "Cập nhật thông tin và mật khẩu thành công!";
                    }
                    else
                    {
                        ViewBag.Error = "Mật khẩu cũ không chính xác!";
                        return View(user);
                    }
                }
                else
                {
                    ViewBag.Message = "Cập nhật thông tin thành công!";
                }
            }
            return View(user);
        }

        // ĐIỀU HƯỚNG VỀ LOGIN KHI ĐĂNG XUẤT
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}