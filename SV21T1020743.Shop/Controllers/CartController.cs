using Microsoft.AspNetCore.Mvc;
using SV21T1020743.BusinessLayers;
using SV21T1020743.Models.Sales;
using SV21T1020743.Shop.AppCodes;

namespace SV21T1020743.Shop.Controllers
{
    public class CartController : Controller
    {
        public IActionResult Index()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            return View(cart);
        }

        [HttpPost]
        public async Task<IActionResult> AddToCart(int id, int quantity = 1)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product != null)
            {
                var item = new OrderDetailViewInfo()
                {
                    ProductID = product.ProductID,
                    ProductName = product.ProductName,
                    Photo = product.Photo,
                    Unit = product.Unit,
                    SalePrice = product.Price, // Lấy giá gốc từ Database
                    Quantity = quantity
                };
                ShoppingCartService.AddCartItem(item);
            }
            var currentCart = ShoppingCartService.GetShoppingCart();
            return Json(new { success = true, cartCount = currentCart.Sum(x => x.Quantity) });
        }

        // Bổ sung: Giảm 1 sản phẩm (Khắc phục lỗi 404 khi bấm dấu trừ)
        public IActionResult Remove(int id)
        {
            ShoppingCartService.RemoveCartItem(id);
            return RedirectToAction("Index");
        }

        // Bổ sung: Xóa toàn bộ 1 dòng sản phẩm (Thùng rác)
        public IActionResult DeleteAllOfItem(int id)
        {
            ShoppingCartService.DeleteCartItem(id);
            return RedirectToAction("Index");
        }

        // Bổ sung: Xóa sạch giỏ hàng
        public IActionResult Clear()
        {
            ShoppingCartService.ClearCart();
            return RedirectToAction("Index");
        }

        public IActionResult Checkout(int[] selectedProducts)
        {
            var cart = ShoppingCartService.GetShoppingCart();
            var checkoutItems = (selectedProducts == null || selectedProducts.Length == 0)
                                ? cart : cart.Where(x => selectedProducts.Contains(x.ProductID)).ToList();

            if (checkoutItems.Count == 0) return RedirectToAction("Index");
            ApplicationContext.SetSessionData("CheckoutItems", checkoutItems);
            return View(checkoutItems);
        }

        [HttpPost]
        public async Task<IActionResult> InitOrder(string customerName, string phone, string address, string province)
        {
            var checkoutItems = ApplicationContext.GetSessionData<List<OrderDetailViewInfo>>("CheckoutItems");
            if (checkoutItems == null || checkoutItems.Count == 0) return RedirectToAction("Index");

            try
            {
                ApplicationContext.SetSessionData("CustomerName_History", customerName);

                var orderData = new Order()
                {
                    OrderTime = DateTime.Now,
                    DeliveryAddress = address,
                    DeliveryProvince = province,
                    Status = OrderStatusEnum.New,
                    CustomerID = null
                };

                int orderID = await SalesDataService.AddOrderAsync(orderData);
                if (orderID > 0)
                {
                    foreach (var item in checkoutItems)
                    {
                        await SalesDataService.AddDetailAsync(new OrderDetail()
                        {
                            OrderID = orderID,
                            ProductID = item.ProductID,
                            Quantity = item.Quantity,
                            SalePrice = item.SalePrice
                        });
                    }
                    ShoppingCartService.ClearCart();
                    return View("OrderSuccess");
                }
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                return Content("Lỗi: " + ex.Message);
            }
        }
    }
}