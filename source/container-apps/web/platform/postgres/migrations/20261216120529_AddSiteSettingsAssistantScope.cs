using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeWarp.Architecture.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261216120529_AddSiteSettingsAssistantScope : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "AssistantScopeMode",
            schema: "identity",
            table: "site_settings",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "ScopeInstructions",
            schema: "identity",
            table: "site_settings",
            type: "character varying(2000)",
            maxLength: 2000,
            nullable: false,
            defaultValue: "");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AssistantScopeMode",
            schema: "identity",
            table: "site_settings");

        migrationBuilder.DropColumn(
            name: "ScopeInstructions",
            schema: "identity",
            table: "site_settings");
    }
}
