using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanionPersistence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CompanionProfiles",
                columns: table => new
                {
                    Slot = table.Column<int>(type: "INTEGER", nullable: false),
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanionProfiles", x => x.Slot);
                    table.CheckConstraint("CK_CompanionProfiles_Name", "length(\"Name\") BETWEEN 1 AND 30");
                    table.CheckConstraint("CK_CompanionProfiles_Slot", "\"Slot\" = 1");
                });

            migrationBuilder.CreateIndex(
                name: "IX_CompanionProfiles_Id",
                table: "CompanionProfiles",
                column: "Id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CompanionProfiles");
        }
    }
}
