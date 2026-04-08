using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SV21T1020743.Models
{
    internal class OrderSearchInput
    {
        public OrderSearchInput() { }
        public OrderSearchInput(int id) { }
        public int Id { get; set; }
        public string Name { get; set; }
        = string.Empty;
        public string Description { get; set; }
        = string.Empty;
        public string Type { get; set; }
        = string.Empty;
        public int OrderId { get; set; }
        = 0;
        public string OrderName { get; set; }
        = string.Empty;
        public int OrderType { get; set; }
        = 0;
        public int OrderOrderId
        {
            get; set;

        }
    }
}
