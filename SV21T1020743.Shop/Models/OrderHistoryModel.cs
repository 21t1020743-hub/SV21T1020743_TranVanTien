using System;
using SV21T1020743.Models.Sales;

namespace SV21T1020743.Shop.Models
{
    public class OrderHistoryModel
    {
        public int OrderID { get; set; }
        public DateTime OrderTime { get; set; }
        public string CustomerName { get; set; } = "";
        public string StatusDescription { get; set; } = "";
    }
}