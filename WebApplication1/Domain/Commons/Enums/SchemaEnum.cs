using System.ComponentModel;

namespace WebApplication1.Domain.Commons.Enums
{
    public enum SchemaEnum
    {
        [Description("public")] PUBLIC,
        [Description("Tranasction")] TRANSACTION,
        [Description("Master")] MASTER,
    }
}
