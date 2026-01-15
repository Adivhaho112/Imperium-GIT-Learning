using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace IMP_AIInterface.Models
{
    public class CM_Inventory
    {
        public string StockCode { get; set; }
        public string Description { get; set; }
        public string Warehouse { get; set; }
        public decimal QuantityOnHand { get; set; }
        public decimal QuantityAllocated { get; set; }
        public decimal Available => QuantityOnHand - QuantityAllocated;
        public decimal Cost { get; set; } = 0;
    }


}