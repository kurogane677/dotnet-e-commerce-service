using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecommerce.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderCheckoutIdempotency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "idempotency_actor_id",
                schema: "transaction",
                table: "orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "idempotency_fingerprint",
                schema: "transaction",
                table: "orders",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "idempotency_key",
                schema: "transaction",
                table: "orders",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_orders_idempotency_actor_id_idempotency_key",
                schema: "transaction",
                table: "orders",
                columns: new[] { "idempotency_actor_id", "idempotency_key" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_orders_idempotency_actor_id_idempotency_key",
                schema: "transaction",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "idempotency_actor_id",
                schema: "transaction",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "idempotency_fingerprint",
                schema: "transaction",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "idempotency_key",
                schema: "transaction",
                table: "orders");
        }
    }
}
