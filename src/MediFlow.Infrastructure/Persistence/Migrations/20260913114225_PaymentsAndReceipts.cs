using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediFlow.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PaymentsAndReceipts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "receipt_number_sequence");

            migrationBuilder.AddColumn<Guid>(
                name: "CashierUserId",
                table: "sales",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CompletedAtUtc",
                table: "sales",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompletionKey",
                table: "sales",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceiptNumber",
                table: "sales",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "payments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SaleId = table.Column<Guid>(type: "uuid", nullable: false),
                    Method = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    AmountMinor = table.Column<long>(type: "bigint", nullable: false),
                    Currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    Reference = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    ReceivedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReceivedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_payments_sales_SaleId",
                        column: x => x.SaleId,
                        principalTable: "sales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payments_users_ReceivedByUserId",
                        column: x => x.ReceivedByUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_sales_CashierUserId",
                table: "sales",
                column: "CashierUserId");

            migrationBuilder.CreateIndex(
                name: "IX_sales_CompletionKey",
                table: "sales",
                column: "CompletionKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sales_ReceiptNumber",
                table: "sales",
                column: "ReceiptNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payments_ReceivedByUserId",
                table: "payments",
                column: "ReceivedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_payments_SaleId",
                table: "payments",
                column: "SaleId");

            migrationBuilder.AddForeignKey(
                name: "FK_sales_users_CashierUserId",
                table: "sales",
                column: "CashierUserId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_sales_users_CashierUserId",
                table: "sales");

            migrationBuilder.DropTable(
                name: "payments");

            migrationBuilder.DropIndex(
                name: "IX_sales_CashierUserId",
                table: "sales");

            migrationBuilder.DropIndex(
                name: "IX_sales_CompletionKey",
                table: "sales");

            migrationBuilder.DropIndex(
                name: "IX_sales_ReceiptNumber",
                table: "sales");

            migrationBuilder.DropColumn(
                name: "CashierUserId",
                table: "sales");

            migrationBuilder.DropColumn(
                name: "CompletedAtUtc",
                table: "sales");

            migrationBuilder.DropColumn(
                name: "CompletionKey",
                table: "sales");

            migrationBuilder.DropColumn(
                name: "ReceiptNumber",
                table: "sales");

            migrationBuilder.DropSequence(
                name: "receipt_number_sequence");
        }
    }
}
