using Microsoft.AspNetCore.Mvc;
using SV21T1020743.BusinessLayers;
using SV21T1020743.Models.Sales;
using SV21T1020743.Models.Common;
using SV21T1020743.Shop.AppCodes;

namespace SV21T1020743.Shop.Controllers
{
    [Route("Account")]
    public class OrderController : Controller
    {
        [Route("Orders")]
        public async Task<IActionResult> History()
        {
            string sessionCustomerName = (ApplicationContext.GetSessionData<string>("CustomerName_History") ?? "Khách hàng").Trim();

            var input = new OrderSearchInput()
            {
                Page = 1,
                PageSize = 100,
                Status = 0,
                SearchValue = "" 
            };

            var result = await SalesDataService.ListOrdersAsync(input);
            var model = new List<SV21T1020743.Shop.Models.OrderHistoryModel>();

            if (result.DataItems != null)
            {
                foreach (var item in result.DataItems)
                {
                    if (item.OrderID >= 1000)
                    {
                        string description = item.Status switch
                        {
                            OrderStatusEnum.New => "Vừa đặt (Chờ duyệt)",
                            OrderStatusEnum.Accepted => "Đã xác nhận",
                            OrderStatusEnum.Shipping => "Đang giao hàng",
                            OrderStatusEnum.Completed => "Thành công",
                            _ => "Khác"
                        };

                        model.Add(new SV21T1020743.Shop.Models.OrderHistoryModel()
                        {
                            OrderID = item.OrderID,
                            OrderTime = item.OrderTime,
                            // ÉP HIỂN THỊ TÊN: Nếu DB trống tên, lấy tên từ Session đắp vào
                            CustomerName = string.IsNullOrEmpty(item.CustomerName) ? sessionCustomerName : item.CustomerName,
                            StatusDescription = description
                        });
                    }
                }
            }
            return View(model);
        }

        [Route("OrderDetails/{id}")]
        public async Task<IActionResult> Details(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return NotFound();

            var details = await SalesDataService.ListDetailsAsync(id);
            ViewBag.Order = order;
            return View(details);
        }
    }
}