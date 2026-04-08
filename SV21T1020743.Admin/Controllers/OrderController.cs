using LiteCommerce.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV21T1020743.Admin.AppCodes;
using SV21T1020743.BusinessLayers;
using SV21T1020743.Models.Catalog;
using SV21T1020743.Models.Common;
using SV21T1020743.Models.Sales;
using System.Linq;
using System.Threading.Tasks;

namespace SV21T1020743.Admin.Controllers
{
    /// <summary>
    /// Controller quản lý thông tin và các nghiệp vụ liên quan đến Đơn hàng (Order)
    /// </summary>
    [Authorize(Roles = $"{WebUserRoles.Sales}, {WebUserRoles.Administrator }")]
    public class OrderController : Controller
    {
        private const string ORDER_SEARCH = "OrderSearchInput";
        private const string PRODUCT_SEARCH = "ProductSearch";
        // private const string PRODUCT_SEARCH = "SearchProductToSale";

        // ==========================================================
        // QUẢN LÝ DANH SÁCH VÀ LẬP ĐƠN HÀNG
        // ==========================================================

        /// <summary>
        /// Hiển thị form tìm kiếm đơn hàng với điều kiện được khôi phục từ session
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<OrderSearchInput>(ORDER_SEARCH);
            if (input == null)
                input = new OrderSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                    Status = 0,
                    DateFrom = null,
                    DateTo = null
                };
            ViewBag.Title = "Quản lý đơn hàng";
            return View(input);
        }

        /// <summary>
        /// Tìm kiếm đơn hàng và trả về kết quả dạng partial (không có layout)
        /// </summary>
        public async Task<IActionResult> Search(OrderSearchInput input)
        {
            var result = await SalesDataService.ListOrdersAsync(input);
            ApplicationContext.SetSessionData(ORDER_SEARCH, input);
            return View(result);
        }

        /// <summary>
        /// Hiển thị trang lập đơn hàng mới
        /// </summary>
        [HttpGet]
        public IActionResult Create()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);
            if (input == null)
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = 3
                };
            return View();
        }

        /// <summary>
        /// Xử lý lưu đơn hàng mới
        /// </summary>
        [HttpPost]
        public IActionResult Create(int customerID, int shipperID)
        {
            // Chức năng lập đơn hàng hiện được xử lý qua API CreateOrder + giỏ hàng session.
            return RedirectToAction("Create");
        }

        /// <summary>
        /// Hiển thị chi tiết đơn hàng
        /// </summary>
        public async Task<IActionResult> Detail(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            var details = await SalesDataService.ListDetailsAsync(id);

            ViewBag.Title = "Chi tiết đơn hàng";
            ViewBag.OrderDetails = details;
            return View(model);
        }

        /// <summary>
        /// Hiển thị chi tiết đơn hàng (alias)
        /// </summary>
        public IActionResult Details(int id = 0)
        {
            return RedirectToAction("Detail", new { id });
        }


        public async Task<IActionResult> ProductSearch(ProductSearchInput input)
        {
            if (input.PageSize == 0) input.PageSize = 3;
            var result = await CatalogDataService.ListProductsAsync(input);
            return View(result);
        }
        // ==========================================================
        // QUẢN LÝ GIỎ HÀNG
        // ==========================================================

        public IActionResult ShowCart()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            return View(cart);
        }

        [HttpPost]
        public async Task<IActionResult> AddCartItem(int productID, int quantity, decimal price)
        {
            if (quantity <= 0)
                return Json(new ApiResult(0, "Số lượng không hợp lệ"));
            if (price < 0)
                return Json(new ApiResult(0, "Giá bán không hợp lệ"));
            
            var product = await CatalogDataService.GetProductAsync(productID);
            if (product == null)
                return Json(new ApiResult(0, "Mặt hàng không tồn tại"));
            if (!product.IsSelling)
                return Json(new ApiResult(0, "Mặt hàng này hiện đã ngưng bán"));

            ShoppingCartService.AddCartItem(new OrderDetailViewInfo() {
                ProductID = product.ProductID,
                Quantity = quantity,
                SalePrice = price,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = product.Photo ?? "nophoto.png"
            });

            return Json(new ApiResult(1));
        }

        [HttpGet]
        public async Task<IActionResult> EditCartItem(int id = 0, int productID = 0)
        {
            if (id > 0)
            {
                var detail = await SalesDataService.GetDetailAsync(id, productID);
                if (detail == null) return Content("Mặt hàng không tồn tại trong đơn hàng!");
                return View(detail);
            }

            var item = ShoppingCartService.GetOrderDetail(productID);
            if (item == null) return Content("Mặt hàng không tồn tại trong giỏ!");
            return View(item);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateCartItem(int productID, int quantity, decimal salePrice, int orderID = 0)
        {
            if (quantity <= 0) return Json(new ApiResult(0, "Số lượng không hợp lệ"));
            if (salePrice < 0) return Json(new ApiResult(0, "Giá không hợp lệ"));

            if (orderID > 0)
            {
                var order = await SalesDataService.GetOrderAsync(orderID);
                if (order == null)
                    return Json(new ApiResult(0, "Đơn hàng không tồn tại"));

                if (order.Status != OrderStatusEnum.New && order.Status != OrderStatusEnum.Accepted)
                    return Json(new ApiResult(0, "Trạng thái đơn hàng không cho phép cập nhật mặt hàng"));

                var result = await SalesDataService.UpdateDetailAsync(new OrderDetail
                {
                    OrderID = orderID,
                    ProductID = productID,
                    Quantity = quantity,
                    SalePrice = salePrice
                });

                return Json(result ? new ApiResult(1) : new ApiResult(0, "Không cập nhật được mặt hàng"));
            }

            ShoppingCartService.UpdateCartItem(productID, quantity, salePrice);
            return Json(new ApiResult(1));
        }

        [HttpGet]
        public async Task<IActionResult> DeleteCartItem(int id = 0, int productID = 0)
        {
            if (id > 0)
            {
                var detail = await SalesDataService.GetDetailAsync(id, productID);
                if (detail == null) return Content("Mặt hàng không tồn tại trong đơn hàng!");
                return View(detail);
            }

            var item = ShoppingCartService.GetOrderDetail(productID);
            if (item == null) return Content("Mặt hàng không tồn tại trong giỏ!");
            return View(item);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteCartItem(int productID, int id = 0, string dummy = "")
        {
            if (id > 0)
            {
                var order = await SalesDataService.GetOrderAsync(id);
                if (order == null)
                    return Json(new ApiResult(0, "Đơn hàng không tồn tại"));

                if (order.Status != OrderStatusEnum.New && order.Status != OrderStatusEnum.Accepted)
                    return Json(new ApiResult(0, "Trạng thái đơn hàng không cho phép xóa mặt hàng"));

                var result = await SalesDataService.DeleteDetailAsync(id, productID);
                return Json(result ? new ApiResult(1) : new ApiResult(0, "Không xóa được mặt hàng"));
            }

            ShoppingCartService.RemoveCartItem(productID);
            return Json(new ApiResult(1));
        }

        [HttpGet]
        public IActionResult ClearCart(int id = 0)
        {
            return View();
        }

        [HttpPost]
        public IActionResult ClearCart()
        {
            ShoppingCartService.ClearCart();
            return Json(new ApiResult(1));
        }
        // ==========================================================
        // XỬ LÝ TRẠNG THÁI ĐƠN HÀNG
        // ==========================================================

        [HttpGet]
        public async Task<IActionResult> Accept(int id = 0)
        {
            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null) return Content("Đơn hàng không tồn tại");

            ViewBag.CanAction = model.Status == OrderStatusEnum.New;
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Accept(int id = 0, string dummy = "")
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
            {
                TempData["ErrorMessage"] = "Đơn hàng không tồn tại";
                return RedirectToAction("Detail", new { id });
            }

            var employeeID = await GetCurrentEmployeeIDAsync(order);
            if (employeeID <= 0)
            {
                TempData["ErrorMessage"] = "Không xác định được nhân viên xử lý";
                return RedirectToAction("Detail", new { id });
            }

            var result = await SalesDataService.AcceptOrderAsync(id, employeeID);
            TempData[result ? "SuccessMessage" : "ErrorMessage"] = result
                ? "Đã duyệt đơn hàng thành công"
                : "Không thể duyệt đơn hàng ở trạng thái hiện tại";

            return RedirectToAction("Detail", new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Shipping(int id = 0)
        {
            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null) return Content("Đơn hàng không tồn tại");

            var input = new PaginationSearchInput
            {
                Page = 1,
                PageSize = 0,
                SearchValue = string.Empty
            };
            var shippers = await PartnerDataService.ListShippersAsync(input);

            ViewBag.CanAction = model.Status == OrderStatusEnum.Accepted;
            ViewBag.Shippers = shippers.DataItems;
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Shipping(int id, int shipperID)
        {
            if (shipperID <= 0)
            {
                TempData["ErrorMessage"] = "Vui lòng chọn người giao hàng";
                return RedirectToAction("Detail", new { id });
            }

            var result = await SalesDataService.ShipOrderAsync(id, shipperID);
            TempData[result ? "SuccessMessage" : "ErrorMessage"] = result
                ? "Đã chuyển giao đơn hàng thành công"
                : "Không thể chuyển giao đơn hàng ở trạng thái hiện tại";

            return RedirectToAction("Detail", new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Finish(int id = 0)
        {
            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null) return Content("Đơn hàng không tồn tại");

            ViewBag.CanAction = model.Status == OrderStatusEnum.Shipping;
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Finish(int id = 0, string dummy = "")
        {
            var result = await SalesDataService.CompleteOrderAsync(id);
            TempData[result ? "SuccessMessage" : "ErrorMessage"] = result
                ? "Đã xác nhận hoàn tất đơn hàng"
                : "Không thể hoàn tất đơn hàng ở trạng thái hiện tại";

            return RedirectToAction("Detail", new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Cancel(int id = 0)
        {
            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null) return Content("Đơn hàng không tồn tại");

            ViewBag.CanAction = model.Status == OrderStatusEnum.New || model.Status == OrderStatusEnum.Accepted;
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Cancel(int id = 0, string dummy = "")
        {
            var result = await SalesDataService.CancelOrderAsync(id);
            TempData[result ? "SuccessMessage" : "ErrorMessage"] = result
                ? "Đã hủy đơn hàng"
                : "Không thể hủy đơn hàng ở trạng thái hiện tại";

            return RedirectToAction("Detail", new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Reject(int id = 0)
        {
            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null) return Content("Đơn hàng không tồn tại");

            ViewBag.CanAction = model.Status == OrderStatusEnum.New;
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Reject(int id = 0, string dummy = "")
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
            {
                TempData["ErrorMessage"] = "Đơn hàng không tồn tại";
                return RedirectToAction("Detail", new { id });
            }

            var employeeID = await GetCurrentEmployeeIDAsync(order);
            if (employeeID <= 0)
            {
                TempData["ErrorMessage"] = "Không xác định được nhân viên xử lý";
                return RedirectToAction("Detail", new { id });
            }

            var result = await SalesDataService.RejectOrderAsync(id, employeeID);
            TempData[result ? "SuccessMessage" : "ErrorMessage"] = result
                ? "Đã từ chối đơn hàng"
                : "Không thể từ chối đơn hàng ở trạng thái hiện tại";

            return RedirectToAction("Detail", new { id });
        }

        // ==========================================================
        // XÓA ĐƠN HÀNG
        // ==========================================================

        [HttpGet]
        public async Task<IActionResult> Delete(int id = 0)
        {
            if (id <= 0)
                return Content("Đơn hàng không tồn tại");

            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null)
                return Content("Đơn hàng không tồn tại");

            ViewBag.CanDelete = CanDeleteOrder(model.Status);
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, string dummy = "")
        {
            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null)
            {
                TempData["ErrorMessage"] = "Đơn hàng không tồn tại";
                return RedirectToAction("Index");
            }

            if (!CanDeleteOrder(model.Status))
            {
                TempData["ErrorMessage"] = "Trạng thái đơn hàng hiện tại không cho phép xóa";
                return RedirectToAction("Detail", new { id });
            }

            var result = await SalesDataService.DeleteOrderAsync(id);
            if (!result)
            {
                TempData["ErrorMessage"] = "Không thể xóa đơn hàng";
                return RedirectToAction("Detail", new { id });
            }

            TempData["SuccessMessage"] = "Đã xóa đơn hàng thành công";
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder(int customerID = 0, string province = "", string address = "")
        {
            if (customerID <= 0)
                return Json(new ApiResult(0, "Vui lòng chọn khách hàng"));
            if (string.IsNullOrWhiteSpace(province))
                return Json(new ApiResult(0, "Vui lòng chọn tỉnh/thành giao hàng"));
            if (string.IsNullOrWhiteSpace(address))
                return Json(new ApiResult(0, "Vui lòng nhập địa chỉ giao hàng"));

            var cart = ShoppingCartService.GetShoppingCart();
            if (cart.Count == 0)
                return Json(new ApiResult(0, "Giỏ hàng trống, không lập được đơn hàng"));

            var order = new Order()
            {
                CustomerID = customerID == 0 ? null : customerID,
                DeliveryProvince = province,
                DeliveryAddress = address
            };
            
            int orderID = await SalesDataService.AddOrderAsync(order);

            foreach (var item in cart)
            {
                var detail = new OrderDetail()
                {
                    OrderID = orderID,
                    ProductID = item.ProductID,
                    Quantity = item.Quantity,
                    SalePrice = item.SalePrice
                };
                await SalesDataService.AddDetailAsync(detail);
            }

            ShoppingCartService.ClearCart();
            return Json(new ApiResult(orderID));
        }

        private static async Task<int> GetCurrentEmployeeIDAsync(OrderViewInfo? order)
        {
            if (order?.EmployeeID.HasValue == true && order.EmployeeID.Value > 0)
                return order.EmployeeID.Value;

            var input = new PaginationSearchInput
            {
                Page = 1,
                PageSize = 1,
                SearchValue = string.Empty
            };

            var employees = await HRDataService.ListEmployeesAsync(input);
            return employees.DataItems.FirstOrDefault()?.EmployeeID ?? 0;
        }

        private static bool CanDeleteOrder(OrderStatusEnum status)
        {
            return status == OrderStatusEnum.New
                   || status == OrderStatusEnum.Cancelled
                   || status == OrderStatusEnum.Rejected;
        }
    }
}