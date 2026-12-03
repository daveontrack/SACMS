using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SCMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSalesReturnsHardening : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                table: "Returns",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "Returns",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BusinessProfileId",
                table: "Returns",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CustomerId",
                table: "Returns",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "Returns",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RefundableAmount",
                table: "Returns",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "RefundedAmount",
                table: "Returns",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "RequestedById",
                table: "Returns",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Subtotal",
                table: "Returns",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxAmount",
                table: "Returns",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "AppliedTaxRate",
                table: "ReturnItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Discount",
                table: "ReturnItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ProductName",
                table: "ReturnItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "QuantityApproved",
                table: "ReturnItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "QuantityReceived",
                table: "ReturnItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "RefundAmount",
                table: "ReturnItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "RestockDecision",
                table: "ReturnItems",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxAmount",
                table: "ReturnItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxableAmount",
                table: "ReturnItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateIndex(
                name: "IX_Returns_BranchId",
                table: "Returns",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Returns_BusinessProfileId",
                table: "Returns",
                column: "BusinessProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_Returns_CustomerId",
                table: "Returns",
                column: "CustomerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Returns_Branches_BranchId",
                table: "Returns",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Returns_BusinessProfiles_BusinessProfileId",
                table: "Returns",
                column: "BusinessProfileId",
                principalTable: "BusinessProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Returns_Customers_CustomerId",
                table: "Returns",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Returns_Branches_BranchId",
                table: "Returns");

            migrationBuilder.DropForeignKey(
                name: "FK_Returns_BusinessProfiles_BusinessProfileId",
                table: "Returns");

            migrationBuilder.DropForeignKey(
                name: "FK_Returns_Customers_CustomerId",
                table: "Returns");

            migrationBuilder.DropIndex(
                name: "IX_Returns_BranchId",
                table: "Returns");

            migrationBuilder.DropIndex(
                name: "IX_Returns_BusinessProfileId",
                table: "Returns");

            migrationBuilder.DropIndex(
                name: "IX_Returns_CustomerId",
                table: "Returns");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "Returns");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "Returns");

            migrationBuilder.DropColumn(
                name: "BusinessProfileId",
                table: "Returns");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                table: "Returns");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "Returns");

            migrationBuilder.DropColumn(
                name: "RefundableAmount",
                table: "Returns");

            migrationBuilder.DropColumn(
                name: "RefundedAmount",
                table: "Returns");

            migrationBuilder.DropColumn(
                name: "RequestedById",
                table: "Returns");

            migrationBuilder.DropColumn(
                name: "Subtotal",
                table: "Returns");

            migrationBuilder.DropColumn(
                name: "TaxAmount",
                table: "Returns");

            migrationBuilder.DropColumn(
                name: "AppliedTaxRate",
                table: "ReturnItems");

            migrationBuilder.DropColumn(
                name: "Discount",
                table: "ReturnItems");

            migrationBuilder.DropColumn(
                name: "ProductName",
                table: "ReturnItems");

            migrationBuilder.DropColumn(
                name: "QuantityApproved",
                table: "ReturnItems");

            migrationBuilder.DropColumn(
                name: "QuantityReceived",
                table: "ReturnItems");

            migrationBuilder.DropColumn(
                name: "RefundAmount",
                table: "ReturnItems");

            migrationBuilder.DropColumn(
                name: "RestockDecision",
                table: "ReturnItems");

            migrationBuilder.DropColumn(
                name: "TaxAmount",
                table: "ReturnItems");

            migrationBuilder.DropColumn(
                name: "TaxableAmount",
                table: "ReturnItems");
        }
    }
}
