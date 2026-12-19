using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialFocusPersistence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "focus_sessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Activity = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    PlannedDurationMinutes = table.Column<int>(type: "INTEGER", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    StartedAtUtcTicks = table.Column<long>(type: "INTEGER", nullable: false),
                    EndedAtUtcTicks = table.Column<long>(type: "INTEGER", nullable: true),
                    LastTransitionAtUtcTicks = table.Column<long>(type: "INTEGER", nullable: false),
                    AccumulatedFocusTimeTicks = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_focus_sessions", x => x.Id);
                    table.CheckConstraint("CK_focus_sessions_accumulated_time", "\"AccumulatedFocusTimeTicks\" >= 0");
                    table.CheckConstraint("CK_focus_sessions_duration", "\"PlannedDurationMinutes\" BETWEEN 1 AND 240");
                });

            migrationBuilder.CreateIndex(
                name: "IX_focus_sessions_LastTransitionAtUtcTicks",
                table: "focus_sessions",
                column: "LastTransitionAtUtcTicks");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "focus_sessions");
        }
    }
}
