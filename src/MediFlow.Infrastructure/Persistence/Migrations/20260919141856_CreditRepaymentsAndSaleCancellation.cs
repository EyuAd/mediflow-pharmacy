using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediFlow.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CreditRepaymentsAndSaleCancellation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CancellationReason",
                table: "sales",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAtUtc",
                table: "sales",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CancelledByUserId",
                table: "sales",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "credit_repayments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SaleId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    AmountMinor = table.Column<long>(type: "bigint", nullable: false),
                    Method = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    Reference = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    ReceivedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReceivedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_credit_repayments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_credit_repayments_sales_SaleId",
                        column: x => x.SaleId,
                        principalTable: "sales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_credit_repayments_users_ReceivedByUserId",
                        column: x => x.ReceivedByUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_sales_CancelledByUserId",
                table: "sales",
                column: "CancelledByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_credit_repayments_IdempotencyKey",
                table: "credit_repayments",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_credit_repayments_ReceivedAtUtc",
                table: "credit_repayments",
                column: "ReceivedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_credit_repayments_ReceivedByUserId",
                table: "credit_repayments",
                column: "ReceivedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_credit_repayments_SaleId",
                table: "credit_repayments",
                column: "SaleId");

            migrationBuilder.AddForeignKey(
                name: "FK_sales_users_CancelledByUserId",
                table: "sales",
                column: "CancelledByUserId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_sales_users_CancelledByUserId",
                table: "sales");

            migrationBuilder.DropTable(
                name: "credit_repayments");

            migrationBuilder.DropIndex(
                name: "IX_sales_CancelledByUserId",
                table: "sales");

            migrationBuilder.DropColumn(
                name: "CancellationReason",
                table: "sales");

            migrationBuilder.DropColumn(
                name: "CancelledAtUtc",
                table: "sales");

            migrationBuilder.DropColumn(
                name: "CancelledByUserId",
                table: "sales");
        }
    }
}
