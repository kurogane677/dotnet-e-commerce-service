using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Ecommerce.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixMembershipSchemaAndSeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_user_memberships_membership_tiers_membership_tier_id",
                table: "user_memberships");

            migrationBuilder.DropIndex(
                name: "ix_user_memberships_user_id",
                table: "user_memberships");

            migrationBuilder.RenameTable(
                name: "user_memberships",
                newName: "user_memberships",
                newSchema: "master");

            migrationBuilder.RenameTable(
                name: "membership_tiers",
                newName: "membership_tiers",
                newSchema: "master");

            migrationBuilder.AlterColumn<decimal>(
                name: "monthly_price",
                schema: "master",
                table: "membership_tiers",
                type: "numeric(10,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric");

            migrationBuilder.InsertData(
                schema: "master",
                table: "membership_tiers",
                columns: new[] { "id", "benefits_json", "created_at", "created_by", "description", "is_active", "monthly_price", "name", "rank", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { new Guid("f0c8a0a0-0a00-4a00-8a00-000000000000"), "{\"discountPercent\":0}", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "SYSTEM", "Free membership", true, 0m, "SILVER", 1, null, null },
                    { new Guid("f1c8a1a1-1a11-4a11-8a11-111111111111"), "{\"discountPercent\":0}", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "SYSTEM", "Entry membership", true, 10_000m, "SILVER", 2, null, null },
                    { new Guid("f2c8a2a2-2a22-4a22-8a22-222222222222"), "{\"discountPercent\":5}", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "SYSTEM", "Gold membership", true, 25_000m, "GOLD", 3, null, null },
                    { new Guid("f3c8a3a3-3a33-4a33-8a33-333333333333"), "{\"discountPercent\":10}", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "SYSTEM", "Premium membership", true, 50_000m, "PLATINUM", 4, null, null }
                });

            migrationBuilder.CreateIndex(
                name: "ix_user_memberships_user_id_status",
                schema: "master",
                table: "user_memberships",
                columns: new[] { "user_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_membership_tiers_name",
                schema: "master",
                table: "membership_tiers",
                column: "name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_user_memberships_membership_tiers_membership_tier_id",
                schema: "master",
                table: "user_memberships",
                column: "membership_tier_id",
                principalSchema: "master",
                principalTable: "membership_tiers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_user_memberships_membership_tiers_membership_tier_id",
                schema: "master",
                table: "user_memberships");

            migrationBuilder.DropIndex(
                name: "ix_user_memberships_user_id_status",
                schema: "master",
                table: "user_memberships");

            migrationBuilder.DropIndex(
                name: "ix_membership_tiers_name",
                schema: "master",
                table: "membership_tiers");

            migrationBuilder.DeleteData(
                schema: "master",
                table: "membership_tiers",
                keyColumn: "id",
                keyValue: new Guid("f1c8a1a1-1a11-4a11-8a11-111111111111"));

            migrationBuilder.DeleteData(
                schema: "master",
                table: "membership_tiers",
                keyColumn: "id",
                keyValue: new Guid("f2c8a2a2-2a22-4a22-8a22-222222222222"));

            migrationBuilder.DeleteData(
                schema: "master",
                table: "membership_tiers",
                keyColumn: "id",
                keyValue: new Guid("f3c8a3a3-3a33-4a33-8a33-333333333333"));

            migrationBuilder.RenameTable(
                name: "user_memberships",
                schema: "master",
                newName: "user_memberships");

            migrationBuilder.RenameTable(
                name: "membership_tiers",
                schema: "master",
                newName: "membership_tiers");

            migrationBuilder.AlterColumn<decimal>(
                name: "monthly_price",
                table: "membership_tiers",
                type: "numeric",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(10,2)");

            migrationBuilder.CreateIndex(
                name: "ix_user_memberships_user_id",
                table: "user_memberships",
                column: "user_id");

            migrationBuilder.AddForeignKey(
                name: "fk_user_memberships_membership_tiers_membership_tier_id",
                table: "user_memberships",
                column: "membership_tier_id",
                principalTable: "membership_tiers",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
