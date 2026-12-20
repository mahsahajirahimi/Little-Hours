using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRewardsPersistence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RewardWallets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Balance = table.Column<int>(type: "INTEGER", nullable: false),
                    SingletonKey = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RewardWallets", x => x.Id);
                    table.CheckConstraint("CK_RewardWallets_Balance", "\"Balance\" >= 0");
                    table.CheckConstraint("CK_RewardWallets_SingletonKey", "\"SingletonKey\" = 1");
                });

            migrationBuilder.CreateTable(
                name: "FocusRewardCredits",
                columns: table => new
                {
                    FocusSessionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Coins = table.Column<int>(type: "INTEGER", nullable: false),
                    WalletId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FocusRewardCredits", x => x.FocusSessionId);
                    table.CheckConstraint("CK_FocusRewardCredits_Coins", "\"Coins\" > 0");
                    table.ForeignKey(
                        name: "FK_FocusRewardCredits_RewardWallets_WalletId",
                        column: x => x.WalletId,
                        principalTable: "RewardWallets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FocusRewardCredits_WalletId",
                table: "FocusRewardCredits",
                column: "WalletId");

            migrationBuilder.CreateIndex(
                name: "IX_RewardWallets_SingletonKey",
                table: "RewardWallets",
                column: "SingletonKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FocusRewardCredits");

            migrationBuilder.DropTable(
                name: "RewardWallets");
        }
    }
}
