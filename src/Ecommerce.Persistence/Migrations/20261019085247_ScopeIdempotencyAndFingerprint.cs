using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecommerce.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ScopeIdempotencyAndFingerprint : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_products_idempotency_key",
                schema: "master",
                table: "products");

            migrationBuilder.AddColumn<Guid>(
                name: "idempotency_actor_id",
                schema: "master",
                table: "products",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "idempotency_fingerprint",
                schema: "master",
                table: "products",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_products_idempotency_actor_id_idempotency_key",
                schema: "master",
                table: "products",
                columns: new[] { "idempotency_actor_id", "idempotency_key" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_products_idempotency_actor_id_idempotency_key",
                schema: "master",
                table: "products");

            migrationBuilder.DropColumn(
                name: "idempotency_actor_id",
                schema: "master",
                table: "products");

            migrationBuilder.DropColumn(
                name: "idempotency_fingerprint",
                schema: "master",
                table: "products");

            migrationBuilder.CreateIndex(
                name: "ix_products_idempotency_key",
                schema: "master",
                table: "products",
                column: "idempotency_key",
                unique: true);
        }
    }
}
