using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyERP.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPhase16Indexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Sales_SaleDate",
                schema: "pos",
                table: "Sales",
                column: "SaleDate");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_AssignedTo",
                schema: "crm",
                table: "Opportunities",
                column: "AssignedTo");

            migrationBuilder.CreateIndex(
                name: "IX_Leads_AssignedTo",
                schema: "crm",
                table: "Leads",
                column: "AssignedTo");

            migrationBuilder.CreateIndex(
                name: "IX_FollowUps_AssignedTo",
                schema: "crm",
                table: "FollowUps",
                column: "AssignedTo");

            migrationBuilder.CreateIndex(
                name: "IX_Activities_AssignedTo",
                schema: "crm",
                table: "Activities",
                column: "AssignedTo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Sales_SaleDate",
                schema: "pos",
                table: "Sales");

            migrationBuilder.DropIndex(
                name: "IX_Opportunities_AssignedTo",
                schema: "crm",
                table: "Opportunities");

            migrationBuilder.DropIndex(
                name: "IX_Leads_AssignedTo",
                schema: "crm",
                table: "Leads");

            migrationBuilder.DropIndex(
                name: "IX_FollowUps_AssignedTo",
                schema: "crm",
                table: "FollowUps");

            migrationBuilder.DropIndex(
                name: "IX_Activities_AssignedTo",
                schema: "crm",
                table: "Activities");
        }
    }
}
