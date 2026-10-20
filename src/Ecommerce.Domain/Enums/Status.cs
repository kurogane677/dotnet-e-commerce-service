using System.ComponentModel;

namespace Ecommerce.Domain.Commons.Enums
{
    public enum STATUS
    {
        [Description("Pending")] PENDING,
        [Description("Paid")] PAID,
        [Description("Processing")] PROCESSING,
        [Description("Shipped")] SHIPPED,
        [Description("Delivered")] DELIVERED,
        [Description("Cancelled")] CANCELLED,
        [Description("Returned")] RETURNED,
        [Description("Refunded")] REFUNDED,
    }
}
