using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeWarp.Architecture.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261225120421_AccountMerges : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "account_merges",
            schema: "identity",
            columns: table => new
            {
                Id = table.Column<string>(type: "text", nullable: false),
                SourcePrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                TargetPrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                CredentialId = table.Column<Guid>(type: "uuid", nullable: false),
                MergedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_account_merges", x => x.Id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "account_merges",
            schema: "identity");
    }
}
