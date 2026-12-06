using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeWarp.Architecture.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261206022902_ReplaceAllowNewPasskeyAccountsWithPasskeyAudience : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "PasskeyAudience",
            schema: "identity",
            table: "site_settings",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.Sql(
            "UPDATE identity.site_settings SET \"PasskeyAudience\" = CASE WHEN \"AllowNewPasskeyAccounts\" THEN 0 ELSE 1 END;");

        migrationBuilder.DropColumn(
            name: "AllowNewPasskeyAccounts",
            schema: "identity",
            table: "site_settings");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "AllowNewPasskeyAccounts",
            schema: "identity",
            table: "site_settings",
            type: "boolean",
            nullable: false,
            defaultValue: true);

        migrationBuilder.Sql(
            "UPDATE identity.site_settings SET \"AllowNewPasskeyAccounts\" = (\"PasskeyAudience\" = 0);");

        migrationBuilder.DropColumn(
            name: "PasskeyAudience",
            schema: "identity",
            table: "site_settings");
    }
}
