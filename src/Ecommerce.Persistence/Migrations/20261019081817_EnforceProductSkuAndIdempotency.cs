using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecommerce.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EnforceProductSkuAndIdempotency : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE master.products p SET sku = UPPER(LEFT(REGEXP_REPLACE(TRIM(p.name), '[^[:alnum:]]+', '_', 'g'), 10) || '_' || EXTRACT(EPOCH FROM p.created_at)::bigint::text || '_' || RIGHT(REPLACE(p.id::text, '-', ''), 8)) WHERE p.sku IS NULL OR BTRIM(p.sku) = '';");

            migrationBuilder.AlterColumn<string>(
                name: "sku",
                schema: "master",
                table: "products",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "idempotency_key",
                schema: "master",
                table: "products",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_products_idempotency_key",
                schema: "master",
                table: "products",
                column: "idempotency_key",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_products_idempotency_key",
                schema: "master",
                table: "products");

            migrationBuilder.DropColumn(
                name: "idempotency_key",
                schema: "master",
                table: "products");

            migrationBuilder.AlterColumn<string>(
                name: "sku",
                schema: "master",
                table: "products",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);
        }
    }
}
