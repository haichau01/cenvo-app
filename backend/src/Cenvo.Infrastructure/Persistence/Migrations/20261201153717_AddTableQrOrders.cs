using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cenvo.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTableQrOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "customer_phone",
                table: "online_order",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);

            migrationBuilder.AddColumn<int>(
                name: "channel",
                table: "online_order",
                type: "integer",
                nullable: false,
                defaultValue: 1); // existing orders are pickup orders

            migrationBuilder.AddColumn<Guid>(
                name: "table_id",
                table: "online_order",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "table_name",
                table: "online_order",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "qr_token",
                table: "dining_table",
                type: "character varying(22)",
                maxLength: 22,
                nullable: false,
                defaultValue: "");

            // Existing tables get their own random secret (gen_random_uuid: 122 random bits) before the unique index.
            migrationBuilder.Sql("UPDATE dining_table SET qr_token = translate(rtrim(encode(uuid_send(gen_random_uuid()), 'base64'), '='), '+/', '-_');");

            migrationBuilder.CreateIndex(
                name: "ix_online_order_branch_id_table_id_status",
                table: "online_order",
                columns: new[] { "branch_id", "table_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_dining_table_qr_token",
                table: "dining_table",
                column: "qr_token",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_online_order_branch_id_table_id_status",
                table: "online_order");

            migrationBuilder.DropIndex(
                name: "ix_dining_table_qr_token",
                table: "dining_table");

            migrationBuilder.DropColumn(
                name: "channel",
                table: "online_order");

            migrationBuilder.DropColumn(
                name: "table_id",
                table: "online_order");

            migrationBuilder.DropColumn(
                name: "table_name",
                table: "online_order");

            migrationBuilder.DropColumn(
                name: "qr_token",
                table: "dining_table");

            migrationBuilder.Sql("UPDATE online_order SET customer_phone = '' WHERE customer_phone IS NULL;");

            migrationBuilder.AlterColumn<string>(
                name: "customer_phone",
                table: "online_order",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);
        }
    }
}
