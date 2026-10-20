using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecommerce.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProductImageManagementFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_product_images_product_id",
                schema: "master",
                table: "product_images");

            migrationBuilder.AlterColumn<int>(
                name: "sort_order",
                schema: "master",
                table: "product_images",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<DateTime>(
                name: "created_at",
                schema: "master",
                table: "product_images",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "CURRENT_TIMESTAMP");

            migrationBuilder.AddColumn<bool>(
                name: "is_primary",
                schema: "master",
                table: "product_images",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "ix_product_images_product_id_sort_order",
                schema: "master",
                table: "product_images",
                columns: new[] { "product_id", "sort_order" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_product_images_product_id_sort_order",
                schema: "master",
                table: "product_images");

            migrationBuilder.DropColumn(
                name: "created_at",
                schema: "master",
                table: "product_images");

            migrationBuilder.DropColumn(
                name: "is_primary",
                schema: "master",
                table: "product_images");

            migrationBuilder.AlterColumn<int>(
                name: "sort_order",
                schema: "master",
                table: "product_images",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "ix_product_images_product_id",
                schema: "master",
                table: "product_images",
                column: "product_id");
        }
    }
}
