using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeWarp.Architecture.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228012419_FooterLinks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "FooterLinks",
            schema: "identity",
            table: "site_settings",
            type: "jsonb",
            nullable: false,
            defaultValueSql: "'[{\"Name\":\"GitHub\",\"Address\":\"\",\"Icon\":\"GitHub\"},{\"Name\":\"X\",\"Address\":\"\",\"Icon\":\"X\"},{\"Name\":\"Discord\",\"Address\":\"\",\"Icon\":\"Discord\"},{\"Name\":\"LinkedIn\",\"Address\":\"\",\"Icon\":\"LinkedIn\"},{\"Name\":\"YouTube\",\"Address\":\"\",\"Icon\":\"YouTube\"},{\"Name\":\"Email\",\"Address\":\"\",\"Icon\":\"Email\"}]'::jsonb");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "FooterLinks",
            schema: "identity",
            table: "site_settings");
    }
}
