using Shared.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Dto
{
    public class ChangeOrderStatusRequest
    {
        public OrderStatus TargetStatus { get; set; }
    }
}
