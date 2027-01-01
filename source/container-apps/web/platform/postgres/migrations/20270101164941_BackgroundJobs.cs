using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeWarp.Architecture.Persistence.Migrations;

/// <inheritdoc />
public partial class _20270101164941_BackgroundJobs : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "jobs");

        migrationBuilder.CreateTable(
            name: "jobs",
            schema: "jobs",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                attempt = table.Column<int>(type: "integer", nullable: false),
                cancel_requested = table.Column<bool>(type: "boolean", nullable: false),
                claim_token = table.Column<Guid>(type: "uuid", nullable: true),
                finished_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                idempotency_key = table.Column<string>(type: "text", nullable: true),
                lease_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                next_run_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                payload = table.Column<string>(type: "jsonb", nullable: false),
                payload_version = table.Column<int>(type: "integer", nullable: false),
                singleton_key = table.Column<string>(type: "text", nullable: true),
                status = table.Column<string>(type: "text", nullable: false),
                type_name = table.Column<string>(type: "text", nullable: false),
                worker_id = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_jobs", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_jobs_claim_token",
            schema: "jobs",
            table: "jobs",
            column: "claim_token",
            unique: true,
            filter: "claim_token IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_jobs_idempotency_key",
            schema: "jobs",
            table: "jobs",
            column: "idempotency_key",
            unique: true,
            filter: "idempotency_key IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_jobs_lease_until",
            schema: "jobs",
            table: "jobs",
            column: "lease_until",
            filter: "status = 'leased'");

        migrationBuilder.CreateIndex(
            name: "IX_jobs_next_run_at",
            schema: "jobs",
            table: "jobs",
            column: "next_run_at",
            filter: "status = 'pending'");

        migrationBuilder.CreateIndex(
            name: "IX_jobs_singleton_key",
            schema: "jobs",
            table: "jobs",
            column: "singleton_key",
            unique: true,
            filter: "singleton_key IS NOT NULL AND status IN ('pending', 'leased')");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "jobs",
            schema: "jobs");
    }
}
