using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeWarp.Architecture.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261211040000_RenameSiteSettingsByokMode : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "XaiByokMode",
            schema: "identity",
            table: "site_settings",
            newName: "AiByokMode");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "AiByokMode",
            schema: "identity",
            table: "site_settings",
            newName: "XaiByokMode");
    }
}
