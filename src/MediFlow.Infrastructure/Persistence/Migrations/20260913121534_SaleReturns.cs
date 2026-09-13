using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MediFlow.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SaleReturns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "sale_returns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SaleId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    RefundTotalMinor = table.Column<long>(type: "bigint", nullable: false),
                    Currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    ApprovedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ApprovedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExecutedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ExecutedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletionKey = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sale_returns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sale_returns_sales_SaleId",
                        column: x => x.SaleId,
                        principalTable: "sales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sale_returns_users_ApprovedByUserId",
                        column: x => x.ApprovedByUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sale_returns_users_ExecutedByUserId",
                        column: x => x.ExecutedByUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "refunds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReturnId = table.Column<Guid>(type: "uuid", nullable: false),
                    Method = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    AmountMinor = table.Column<long>(type: "bigint", nullable: false),
                    Currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    Reference = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    ExecutedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_refunds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_refunds_sale_returns_ReturnId",
                        column: x => x.ReturnId,
                        principalTable: "sale_returns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_refunds_users_ExecutedByUserId",
                        column: x => x.ExecutedByUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "return_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReturnId = table.Column<Guid>(type: "uuid", nullable: false),
                    SaleItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    RefundMinor = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_return_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_return_items_sale_items_SaleItemId",
                        column: x => x.SaleItemId,
                        principalTable: "sale_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_return_items_sale_returns_ReturnId",
                        column: x => x.ReturnId,
                        principalTable: "sale_returns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "return_allocations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReturnItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    BatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_return_allocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_return_allocations_medicine_batches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "medicine_batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_return_allocations_return_items_ReturnItemId",
                        column: x => x.ReturnItemId,
                        principalTable: "return_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "permissions",
                columns: new[] { "Id", "Code" },
                values: new object[,]
                {
                    { new Guid("a0000000-0000-0000-0000-000000000016"), "returns.approve" },
                    { new Guid("a0000000-0000-0000-0000-000000000017"), "returns.execute" }
                });

            migrationBuilder.InsertData(
                table: "role_permissions",
                columns: new[] { "PermissionId", "RoleId" },
                values: new object[,]
                {
                    { new Guid("a0000000-0000-0000-0000-000000000016"), new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("a0000000-0000-0000-0000-000000000017"), new Guid("11111111-1111-1111-1111-111111111111") },
                    { new Guid("a0000000-0000-0000-0000-000000000017"), new Guid("33333333-3333-3333-3333-333333333333") }
                });

            migrationBuilder.CreateIndex(
                name: "IX_refunds_ExecutedByUserId",
                table: "refunds",
                column: "ExecutedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_refunds_ReturnId",
                table: "refunds",
                column: "ReturnId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_return_allocations_BatchId",
                table: "return_allocations",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_return_allocations_ReturnItemId",
                table: "return_allocations",
                column: "ReturnItemId");

            migrationBuilder.CreateIndex(
                name: "IX_return_items_ReturnId",
                table: "return_items",
                column: "ReturnId");

            migrationBuilder.CreateIndex(
                name: "IX_return_items_SaleItemId",
                table: "return_items",
                column: "SaleItemId");

            migrationBuilder.CreateIndex(
                name: "IX_sale_returns_ApprovedByUserId",
                table: "sale_returns",
                column: "ApprovedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_sale_returns_CompletionKey",
                table: "sale_returns",
                column: "CompletionKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sale_returns_ExecutedByUserId",
                table: "sale_returns",
                column: "ExecutedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_sale_returns_SaleId",
                table: "sale_returns",
                column: "SaleId");

            migrationBuilder.CreateIndex(
                name: "IX_sale_returns_Status_ApprovedAtUtc",
                table: "sale_returns",
                columns: new[] { "Status", "ApprovedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "refunds");

            migrationBuilder.DropTable(
                name: "return_allocations");

            migrationBuilder.DropTable(
                name: "return_items");

            migrationBuilder.DropTable(
                name: "sale_returns");

            migrationBuilder.DeleteData(
                table: "role_permissions",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { new Guid("a0000000-0000-0000-0000-000000000016"), new Guid("11111111-1111-1111-1111-111111111111") });

            migrationBuilder.DeleteData(
                table: "role_permissions",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { new Guid("a0000000-0000-0000-0000-000000000017"), new Guid("11111111-1111-1111-1111-111111111111") });

            migrationBuilder.DeleteData(
                table: "role_permissions",
                keyColumns: new[] { "PermissionId", "RoleId" },
                keyValues: new object[] { new Guid("a0000000-0000-0000-0000-000000000017"), new Guid("33333333-3333-3333-3333-333333333333") });

            migrationBuilder.DeleteData(
                table: "permissions",
                keyColumn: "Id",
                keyValue: new Guid("a0000000-0000-0000-0000-000000000016"));

            migrationBuilder.DeleteData(
                table: "permissions",
                keyColumn: "Id",
                keyValue: new Guid("a0000000-0000-0000-0000-000000000017"));
        }
    }
}
