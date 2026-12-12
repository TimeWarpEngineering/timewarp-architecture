using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeWarp.Architecture.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261212120000_FixAgentHumanLinkOpenIndexFilter : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_agent_links_AgentPrincipalId_HumanPrincipalId",
            schema: "agent_links",
            table: "agent_links");

        migrationBuilder.CreateIndex(
            name: "IX_agent_links_AgentPrincipalId_HumanPrincipalId",
            schema: "agent_links",
            table: "agent_links",
            columns: new[] { "AgentPrincipalId", "HumanPrincipalId" },
            unique: true,
            filter: "\"AgentHumanLinkStatus\" IN (1, 2)");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_agent_links_AgentPrincipalId_HumanPrincipalId",
            schema: "agent_links",
            table: "agent_links");

        migrationBuilder.CreateIndex(
            name: "IX_agent_links_AgentPrincipalId_HumanPrincipalId",
            schema: "agent_links",
            table: "agent_links",
            columns: new[] { "AgentPrincipalId", "HumanPrincipalId" },
            unique: true,
            filter: "\"AgentHumanLinkStatus\" IN (1, 2)");
    }
}
