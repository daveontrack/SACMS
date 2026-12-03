using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SCMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBranchManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AlternativePhone",
                table: "Branches",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BusinessProfileId",
                table: "Branches",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Branches",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "Branches",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Branches",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsMainBranch",
                table: "Branches",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Kebele",
                table: "Branches",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Region",
                table: "Branches",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StreetAddress",
                table: "Branches",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Woreda",
                table: "Branches",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Zone",
                table: "Branches",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BranchUsers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BranchUsers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BranchUsers_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Branches_BusinessProfileId",
                table: "Branches",
                column: "BusinessProfileId",
                unique: true,
                filter: "\"IsMainBranch\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_Branches_BusinessProfileId_Code",
                table: "Branches",
                columns: new[] { "BusinessProfileId", "Code" },
                unique: true,
                filter: "\"Code\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Branches_IsActive",
                table: "Branches",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_Branches_Region",
                table: "Branches",
                column: "Region");

            migrationBuilder.CreateIndex(
                name: "IX_BranchUsers_BranchId_UserId",
                table: "BranchUsers",
                columns: new[] { "BranchId", "UserId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Branches_BusinessProfiles_BusinessProfileId",
                table: "Branches",
                column: "BusinessProfileId",
                principalTable: "BusinessProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Branches_BusinessProfiles_BusinessProfileId",
                table: "Branches");

            migrationBuilder.DropTable(
                name: "BranchUsers");

            migrationBuilder.DropIndex(
                name: "IX_Branches_BusinessProfileId",
                table: "Branches");

            migrationBuilder.DropIndex(
                name: "IX_Branches_BusinessProfileId_Code",
                table: "Branches");

            migrationBuilder.DropIndex(
                name: "IX_Branches_IsActive",
                table: "Branches");

            migrationBuilder.DropIndex(
                name: "IX_Branches_Region",
                table: "Branches");

            migrationBuilder.DropColumn(
                name: "AlternativePhone",
                table: "Branches");

            migrationBuilder.DropColumn(
                name: "BusinessProfileId",
                table: "Branches");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Branches");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "Branches");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Branches");

            migrationBuilder.DropColumn(
                name: "IsMainBranch",
                table: "Branches");

            migrationBuilder.DropColumn(
                name: "Kebele",
                table: "Branches");

            migrationBuilder.DropColumn(
                name: "Region",
                table: "Branches");

            migrationBuilder.DropColumn(
                name: "StreetAddress",
                table: "Branches");

            migrationBuilder.DropColumn(
                name: "Woreda",
                table: "Branches");

            migrationBuilder.DropColumn(
                name: "Zone",
                table: "Branches");
        }
    }
}
