using Microsoft.Identity.Client;
using SV21T1020743.Models.Sales;

namespace SV21T1020743.Shop.AppCodes
{
    /// <summary>
    /// cung cấp các chức năng xử lý trên giỏ hàng
    /// (giỏ hàng lưu trong session)
    /// </summary>
    public static class ShoppingCartService
    {
        /// <summary>
        /// tên biển để lưu giỏ hàng trong Session
        /// </summary>
        private const string CART = "ShoppingCart";

        // lấy giỏ hàng từ session
        public static List<OrderDetailViewInfo> GetShoppingCart()
        {
            // Nếu vẫn báo lỗi ApplicationContext, hãy gõ đầy đủ:
            var cart = ApplicationContext.GetSessionData<List<OrderDetailViewInfo>>(CART);
            if (cart == null)
            {
                cart = new List<OrderDetailViewInfo>();
                ApplicationContext.SetSessionData(CART, cart);
            }
            return cart;
        }

        // lấy được thông tin 1 mặt hàng từ giỏ hàng
        public static OrderDetailViewInfo? GetOrderDetail(int productID) // Fix 4 applied here
        {
            var cart = GetShoppingCart();
            return cart.Find(m => m.ProductID == productID);
        }

        // thêm hàng vào giỏ hàng
        public static void AddCartItem(OrderDetailViewInfo item)
        {
            var cart = GetShoppingCart();
            var existsItem = cart.Find(m => m.ProductID == item.ProductID);
            if (existsItem == null)
            {
                cart.Add(item);
            }
            else
            {
                existsItem.Quantity += item.Quantity;
                //existsItem.SalePrice += item.SalePrice;
            }
            ApplicationContext.SetSessionData(CART, cart);
        }

        // cập nhật số lượng và giá của một mặt hàng trong giỏ hàng
        public static void UpdateCartItem(int productID, int quantity, decimal salePrice)
        {
            var cart = GetShoppingCart();
            var item = cart.Find(m => m.ProductID == productID); // Fix 2 applied here

            if (item != null) // Fix 3 applied here
            {
                item.Quantity = quantity;
                item.SalePrice = salePrice;
                ApplicationContext.SetSessionData(CART, cart);
            }
        }

        // xóa một mặt hàng ra khỏi giỏ hàng
        public static void RemoveCartItem(int productID)
        {
            var cart = GetShoppingCart();
            int index = cart.FindIndex(m => m.ProductID == productID);
            if (index >= 0)
            {
                cart.RemoveAt(index);
                ApplicationContext.SetSessionData(CART, cart);
            }
        }

        // xóa giỏ hàng
        public static void ClearCart()
        {
            var cart = new List<OrderDetailViewInfo>();
            ApplicationContext.SetSessionData(CART, cart);
        }

        // Sửa lỗi 'SaveShoppingCart' bằng cách gọi trực tiếp ApplicationContext
        public static void DeleteCartItem(int id)
        {
            var cart = GetShoppingCart();
            var item = cart.FirstOrDefault(x => x.ProductID == id);
            if (item != null)
            {
                cart.Remove(item);
                // Lưu lại giỏ hàng vào Session bằng ApplicationContext
                ApplicationContext.SetSessionData(CART, cart);
            }
        }
    }
}