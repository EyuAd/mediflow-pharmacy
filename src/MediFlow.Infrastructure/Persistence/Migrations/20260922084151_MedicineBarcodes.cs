using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediFlow.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MedicineBarcodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Barcode",
                table: "medicines",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_medicines_Barcode",
                table: "medicines",
                column: "Barcode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_medicines_Barcode",
                table: "medicines");

            migrationBuilder.DropColumn(
                name: "Barcode",
                table: "medicines");
        }
    }
}
