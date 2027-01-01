using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeWarp.Architecture.Persistence.Migrations;

/// <inheritdoc />
public partial class _20270101215051_RecurringSchedules : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "schedules",
            schema: "jobs",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                cron = table.Column<string>(type: "text", nullable: false),
                missed_run = table.Column<string>(type: "text", nullable: false, defaultValue: "once"),
                next_run_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                paused = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                payload = table.Column<string>(type: "jsonb", nullable: false),
                payload_version = table.Column<int>(type: "integer", nullable: false),
                time_zone = table.Column<string>(type: "text", nullable: false),
                type_name = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_schedules", x => x.id);
                table.CheckConstraint("ck_schedule_policy", "missed_run IN ('once', 'skip')");
            });

        migrationBuilder.CreateIndex(
            name: "IX_schedules_next_run_at",
            schema: "jobs",
            table: "schedules",
            column: "next_run_at",
            filter: "NOT paused");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "schedules",
            schema: "jobs");
    }
}
