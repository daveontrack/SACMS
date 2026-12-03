using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SCMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProductBusinessProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BusinessProfileId",
                table: "Products",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BusinessProfileId",
                table: "Categories",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BusinessProfileId",
                table: "Brands",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_BusinessProfileId",
                table: "Products",
                column: "BusinessProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_BusinessProfileId",
                table: "Categories",
                column: "BusinessProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_Brands_BusinessProfileId",
                table: "Brands",
                column: "BusinessProfileId");

            migrationBuilder.AddForeignKey(
                name: "FK_Brands_BusinessProfiles_BusinessProfileId",
                table: "Brands",
                column: "BusinessProfileId",
                principalTable: "BusinessProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Categories_BusinessProfiles_BusinessProfileId",
                table: "Categories",
                column: "BusinessProfileId",
                principalTable: "BusinessProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Products_BusinessProfiles_BusinessProfileId",
                table: "Products",
                column: "BusinessProfileId",
                principalTable: "BusinessProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Brands_BusinessProfiles_BusinessProfileId",
                table: "Brands");

            migrationBuilder.DropForeignKey(
                name: "FK_Categories_BusinessProfiles_BusinessProfileId",
                table: "Categories");

            migrationBuilder.DropForeignKey(
                name: "FK_Products_BusinessProfiles_BusinessProfileId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Products_BusinessProfileId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Categories_BusinessProfileId",
                table: "Categories");

            migrationBuilder.DropIndex(
                name: "IX_Brands_BusinessProfileId",
                table: "Brands");

            migrationBuilder.DropColumn(
                name: "BusinessProfileId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "BusinessProfileId",
                table: "Categories");

            migrationBuilder.DropColumn(
                name: "BusinessProfileId",
                table: "Brands");
        }
    }
}
