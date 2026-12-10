using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeWarp.Architecture.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261210023855_AddProfileAvatars : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "profile_avatars",
            schema: "profiles",
            columns: table => new
            {
                ProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                ContentType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                Hash = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Bytes = table.Column<byte[]>(type: "bytea", nullable: false),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_profile_avatars", x => x.ProfileId);
                table.ForeignKey(
                    name: "FK_profile_avatars_profiles_ProfileId",
                    column: x => x.ProfileId,
                    principalSchema: "profiles",
                    principalTable: "profiles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "profile_avatars",
            schema: "profiles");
    }
}
