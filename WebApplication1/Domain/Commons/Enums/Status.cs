using System.ComponentModel;

namespace WebApplication1.Domain.Commons.Enums
{
    public enum STATUS
    {
        [Description("Pending")] PENDING,
        [Description("Processing")] PROCESSING,
        [Description("Shipped")] SHIPPED,
        [Description("Delivered")] DELIVERED,
        [Description("Cancelled")] CANCELLED,
        [Description("Returned")] RETURNED,
        [Description("Refunded")] REFUNDED,
    }
}
