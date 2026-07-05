using System.ComponentModel;

namespace WebApplication1.Domain.Commons.Enums
{
    public enum RoleEnum
    {
        [Description("Customer")] CUSTOMER,
        [Description("Seller")] SELLER,
        [Description("Admin")] ADMIN
    }
}
