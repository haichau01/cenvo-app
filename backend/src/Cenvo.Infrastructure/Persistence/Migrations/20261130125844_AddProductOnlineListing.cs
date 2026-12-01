using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cenvo.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProductOnlineListing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "description",
                table: "product",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "image_key",
                table: "product",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "show_online",
                table: "product",
                type: "boolean",
                nullable: false,
                defaultValue: true); // decision 2026-11-30: every existing product is listed online until a manager switches it off
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "description",
                table: "product");

            migrationBuilder.DropColumn(
                name: "image_key",
                table: "product");

            migrationBuilder.DropColumn(
                name: "show_online",
                table: "product");
        }
    }
}
