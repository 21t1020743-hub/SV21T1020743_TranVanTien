using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SV21T1020743.Models
{
    internal class OrderViewInfo
    {
           public OrderViewInfo() { }
        public int Id { get; set; } 
        public string Name { get; set; }
        public string Description { get; set; }
        public string Type { get; set; }
        public int OrderId { get; set; }
        public string OrderName { get; set; }
        = string.Empty;
        public string OrderDescription { get; set; }
        = string.Empty;
        public string OrderType { get; set; }
        = string.Empty;
        public string ProductName { get; set; }
        = string.Empty;
        public string ProductDescription { get; set; }
        = string.Empty;
        public string ProductType { get; set; }
        = string.Empty;
           
    }
}
