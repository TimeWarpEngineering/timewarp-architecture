using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeWarp.Architecture.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261217143926_AddAgentLinkDelegationGrant : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "FiledByAgentPrincipalId",
            schema: "feedback",
            table: "feedback_items",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "ActingAgentPrincipalId",
            schema: "feedback",
            table: "feedback_activity",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "GrantExpiresAt",
            schema: "agent_links",
            table: "agent_links",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "GrantedPermissionIds",
            schema: "agent_links",
            table: "agent_links",
            type: "jsonb",
            nullable: false,
            defaultValueSql: "'[]'::jsonb");

        migrationBuilder.AddColumn<bool>(
            name: "GrantsAllPermissions",
            schema: "agent_links",
            table: "agent_links",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "LastDelegatedUseAt",
            schema: "agent_links",
            table: "agent_links",
            type: "timestamp with time zone",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "FiledByAgentPrincipalId",
            schema: "feedback",
            table: "feedback_items");

        migrationBuilder.DropColumn(
            name: "ActingAgentPrincipalId",
            schema: "feedback",
            table: "feedback_activity");

        migrationBuilder.DropColumn(
            name: "GrantExpiresAt",
            schema: "agent_links",
            table: "agent_links");

        migrationBuilder.DropColumn(
            name: "GrantedPermissionIds",
            schema: "agent_links",
            table: "agent_links");

        migrationBuilder.DropColumn(
            name: "GrantsAllPermissions",
            schema: "agent_links",
            table: "agent_links");

        migrationBuilder.DropColumn(
            name: "LastDelegatedUseAt",
            schema: "agent_links",
            table: "agent_links");
    }
}
