using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeWarp.Architecture.Persistence.Migrations;

/// <inheritdoc />
public partial class _20270101132529_MailPreferences : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "mail");

        migrationBuilder.CreateTable(
            name: "preferences",
            schema: "mail",
            columns: table => new
            {
                address = table.Column<string>(type: "text", nullable: false),
                opt_out = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_preferences", x => new { x.address, x.opt_out });
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "preferences",
            schema: "mail");
    }
}
