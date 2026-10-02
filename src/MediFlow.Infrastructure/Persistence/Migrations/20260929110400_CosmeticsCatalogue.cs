using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediFlow.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CosmeticsCatalogue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Brand",
                table: "medicines",
                type: "character varying(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProductKind",
                table: "medicines",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "Medicine");

            migrationBuilder.AddColumn<string>(
                name: "Shade",
                table: "medicines",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Size",
                table: "medicines",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Brand",
                table: "medicines");

            migrationBuilder.DropColumn(
                name: "ProductKind",
                table: "medicines");

            migrationBuilder.DropColumn(
                name: "Shade",
                table: "medicines");

            migrationBuilder.DropColumn(
                name: "Size",
                table: "medicines");
        }
    }
}
