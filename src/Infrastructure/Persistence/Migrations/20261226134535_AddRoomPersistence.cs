using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRoomPersistence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RoomProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    SingletonKey = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoomProfiles", x => x.Id);
                    table.CheckConstraint("CK_RoomProfiles_SingletonKey", "\"SingletonKey\" = 1");
                });

            migrationBuilder.CreateTable(
                name: "RoomInventoryItems",
                columns: table => new
                {
                    ItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                    RoomProfileId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Slot = table.Column<int>(type: "INTEGER", nullable: false),
                    IsEquipped = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoomInventoryItems", x => new { x.RoomProfileId, x.ItemId });
                    table.ForeignKey(
                        name: "FK_RoomInventoryItems_RoomProfiles_RoomProfileId",
                        column: x => x.RoomProfileId,
                        principalTable: "RoomProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RoomProfiles_SingletonKey",
                table: "RoomProfiles",
                column: "SingletonKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RoomInventoryItems");

            migrationBuilder.DropTable(
                name: "RoomProfiles");
        }
    }
}
