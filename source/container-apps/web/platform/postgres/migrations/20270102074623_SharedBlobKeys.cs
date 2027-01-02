using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeWarp.Architecture.Persistence.Migrations;

/// <inheritdoc />
public partial class _20270102074623_SharedBlobKeys : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE feedback.blob_store (
                singleton boolean PRIMARY KEY DEFAULT true CHECK (singleton),
                identity text NOT NULL
            );
            INSERT INTO feedback.blob_store (identity)
            SELECT 'postgres' WHERE EXISTS (SELECT 1 FROM feedback.feedback_attachment_bytes);
            """);

        migrationBuilder.AlterColumn<string>(
            name: "StorageKey",
            schema: "feedback",
            table: "feedback_attachments",
            type: "character varying(162)",
            maxLength: 162,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(80)",
            oldMaxLength: 80);

        migrationBuilder.AlterColumn<string>(
            name: "StorageKey",
            schema: "feedback",
            table: "feedback_attachment_bytes",
            type: "character varying(162)",
            maxLength: 162,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(80)",
            oldMaxLength: 80);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "blob_store", schema: "feedback");

        migrationBuilder.AlterColumn<string>(
            name: "StorageKey",
            schema: "feedback",
            table: "feedback_attachments",
            type: "character varying(80)",
            maxLength: 80,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(162)",
            oldMaxLength: 162);

        migrationBuilder.AlterColumn<string>(
            name: "StorageKey",
            schema: "feedback",
            table: "feedback_attachment_bytes",
            type: "character varying(80)",
            maxLength: 80,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(162)",
            oldMaxLength: 162);
    }
}
