using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeWarp.Architecture.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228021027_FooterLinks : Migration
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
            defaultValueSql: "'[{\"Name\":\"GitHub\",\"Address\":\"\",\"FooterIcon\":\"GitHub\"},{\"Name\":\"X\",\"Address\":\"\",\"FooterIcon\":\"X\"},{\"Name\":\"Discord\",\"Address\":\"\",\"FooterIcon\":\"Discord\"},{\"Name\":\"LinkedIn\",\"Address\":\"\",\"FooterIcon\":\"LinkedIn\"},{\"Name\":\"YouTube\",\"Address\":\"\",\"FooterIcon\":\"YouTube\"},{\"Name\":\"Email\",\"Address\":\"\",\"FooterIcon\":\"Email\"}]'::jsonb");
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
