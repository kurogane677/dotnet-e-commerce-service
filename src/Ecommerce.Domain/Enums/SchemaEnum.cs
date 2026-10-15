using System.ComponentModel;

namespace Ecommerce.Domain.Commons.Enums
{
    public enum SchemaEnum
    {
        [Description("public")] PUBLIC,
        [Description("Tranasction")] TRANSACTION,
        [Description("Master")] MASTER,
    }
}
