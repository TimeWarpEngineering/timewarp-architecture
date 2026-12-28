using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TimeWarp.Architecture.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228031433_AddAccountLocks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "account_locks",
            schema: "identity",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                PrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                IsLocked = table.Column<bool>(type: "boolean", nullable: false),
                Actor = table.Column<string>(type: "text", nullable: false),
                ChangedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_account_locks", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_account_locks_PrincipalId_Id",
            schema: "identity",
            table: "account_locks",
            columns: new[] { "PrincipalId", "Id" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "account_locks",
            schema: "identity");
    }
}
