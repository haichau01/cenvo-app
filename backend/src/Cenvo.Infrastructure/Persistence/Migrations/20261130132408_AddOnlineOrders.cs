using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cenvo.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOnlineOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "bank_account_name",
                table: "app_settings",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "bank_account_number",
                table: "app_settings",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "bank_bin",
                table: "app_settings",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "online_order",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    tracking_token = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    client_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    customer_phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    payment = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    placed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    cafe_order_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cafe_order_code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    confirmed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    confirmed_by_name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    rejected_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    reject_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    rejected_by_name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    refund_due = table.Column<bool>(type: "boolean", nullable: false),
                    refunded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    refunded_by_name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    cancelled_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_online_order", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "online_order_line",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_online_order_line", x => x.id);
                    table.ForeignKey(
                        name: "fk_online_order_line_online_order_order_id",
                        column: x => x.order_id,
                        principalTable: "online_order",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_online_order_line_product_product_id",
                        column: x => x.product_id,
                        principalTable: "product",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "online_order_topping",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    line_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_online_order_topping", x => x.id);
                    table.ForeignKey(
                        name: "fk_online_order_topping_online_order_line_line_id",
                        column: x => x.line_id,
                        principalTable: "online_order_line",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_online_order_topping_product_product_id",
                        column: x => x.product_id,
                        principalTable: "product",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_online_order_branch_id_client_request_id",
                table: "online_order",
                columns: new[] { "branch_id", "client_request_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_online_order_branch_id_code",
                table: "online_order",
                columns: new[] { "branch_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_online_order_branch_id_customer_phone_status",
                table: "online_order",
                columns: new[] { "branch_id", "customer_phone", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_online_order_branch_id_status_placed_at",
                table: "online_order",
                columns: new[] { "branch_id", "status", "placed_at" });

            migrationBuilder.CreateIndex(
                name: "ix_online_order_tracking_token",
                table: "online_order",
                column: "tracking_token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_online_order_line_order_id",
                table: "online_order_line",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_online_order_line_product_id",
                table: "online_order_line",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_online_order_topping_line_id",
                table: "online_order_topping",
                column: "line_id");

            migrationBuilder.CreateIndex(
                name: "ix_online_order_topping_product_id",
                table: "online_order_topping",
                column: "product_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "online_order_topping");

            migrationBuilder.DropTable(
                name: "online_order_line");

            migrationBuilder.DropTable(
                name: "online_order");

            migrationBuilder.DropColumn(
                name: "bank_account_name",
                table: "app_settings");

            migrationBuilder.DropColumn(
                name: "bank_account_number",
                table: "app_settings");

            migrationBuilder.DropColumn(
                name: "bank_bin",
                table: "app_settings");
        }
    }
}
