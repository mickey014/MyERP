using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyERP.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPosCheckout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "IdempotencyKey",
                table: "Sales",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdempotencyKey",
                table: "SaleReturns",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdempotencyKey",
                table: "Customers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sales_IdempotencyKey",
                table: "Sales",
                column: "IdempotencyKey");

            migrationBuilder.CreateIndex(
                name: "IX_SaleReturns_IdempotencyKey",
                table: "SaleReturns",
                column: "IdempotencyKey");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_IdempotencyKey",
                table: "Customers",
                column: "IdempotencyKey");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Sales_IdempotencyKey",
                table: "Sales");

            migrationBuilder.DropIndex(
                name: "IX_SaleReturns_IdempotencyKey",
                table: "SaleReturns");

            migrationBuilder.DropIndex(
                name: "IX_Customers_IdempotencyKey",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                table: "SaleReturns");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                table: "Customers");
        }
    }
}
