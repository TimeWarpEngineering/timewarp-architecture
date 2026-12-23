using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable


namespace TimeWarp.Architecture.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261223154415_Initial : Migration
{
    private static void SeedAndCreateIndexes(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            schema: "identity",
            table: "roles",
            columns: new[] { "Id", "Description", "Name", "Version" },
            values: new object[,]
            {
                { new Guid("80ee3e0c-a8b6-45d6-ba27-7dee2691aa42"), "Template dogfood: demos and diagnostics.", "Developer", 0L },
                { new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc"), "Tenant admin: principals, roles, system settings.", "Administrator", 0L },
                { new Guid("a1b2c3d4-e5f6-4789-a012-3456789abcde"), "Default human principal after passkey login; self-service only.", "Member", 0L },
                { new Guid("b2c3d4e5-f6a7-4890-b123-456789abcdef"), "Marketplace and job oversight (agentic shop ops).", "Operator", 0L }
            });

        migrationBuilder.InsertData(
            schema: "identity",
            table: "role_permissions",
            columns: new[] { "PermissionId", "RoleId" },
            values: new object[,]
            {
                { "agent-link.manage.self", new Guid("80ee3e0c-a8b6-45d6-ba27-7dee2691aa42") },
                { "credential.manage.self", new Guid("80ee3e0c-a8b6-45d6-ba27-7dee2691aa42") },
                { "developer.access", new Guid("80ee3e0c-a8b6-45d6-ba27-7dee2691aa42") },
                { "developer.claims.read", new Guid("80ee3e0c-a8b6-45d6-ba27-7dee2691aa42") },
                { "feedback.file.self", new Guid("80ee3e0c-a8b6-45d6-ba27-7dee2691aa42") },
                { "profile.read", new Guid("80ee3e0c-a8b6-45d6-ba27-7dee2691aa42") },
                { "profile.write", new Guid("80ee3e0c-a8b6-45d6-ba27-7dee2691aa42") },
                { "settings.read", new Guid("80ee3e0c-a8b6-45d6-ba27-7dee2691aa42") },
                { "admin.access", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") },
                { "admin.feedback.manage", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") },
                { "admin.feedback.read", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") },
                { "admin.principals.manage", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") },
                { "admin.principals.read", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") },
                { "admin.profiles.read", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") },
                { "admin.roles.manage", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") },
                { "admin.roles.read", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") },
                { "agent-link.manage.self", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") },
                { "credential.manage.self", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") },
                { "feedback.file.self", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") },
                { "feedback.note", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") },
                { "feedback.read", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") },
                { "feedback.severity", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") },
                { "feedback.status", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") },
                { "profile.read", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") },
                { "profile.write", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") },
                { "settings.read", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") },
                { "settings.write", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") },
                { "agent-link.manage.self", new Guid("a1b2c3d4-e5f6-4789-a012-3456789abcde") },
                { "credential.manage.self", new Guid("a1b2c3d4-e5f6-4789-a012-3456789abcde") },
                { "feedback.file.self", new Guid("a1b2c3d4-e5f6-4789-a012-3456789abcde") },
                { "profile.read", new Guid("a1b2c3d4-e5f6-4789-a012-3456789abcde") },
                { "profile.write", new Guid("a1b2c3d4-e5f6-4789-a012-3456789abcde") },
                { "settings.read", new Guid("a1b2c3d4-e5f6-4789-a012-3456789abcde") },
                { "agent-link.manage.self", new Guid("b2c3d4e5-f6a7-4890-b123-456789abcdef") },
                { "credential.manage.self", new Guid("b2c3d4e5-f6a7-4890-b123-456789abcdef") },
                { "feedback.file.self", new Guid("b2c3d4e5-f6a7-4890-b123-456789abcdef") },
                { "profile.read", new Guid("b2c3d4e5-f6a7-4890-b123-456789abcdef") },
                { "profile.write", new Guid("b2c3d4e5-f6a7-4890-b123-456789abcdef") },
                { "settings.read", new Guid("b2c3d4e5-f6a7-4890-b123-456789abcdef") }
            });

        migrationBuilder.CreateIndex(
            name: "IX_agent_links_AgentPrincipalId_HumanPrincipalId",
            schema: "agent_links",
            table: "agent_links",
            columns: new[] { "AgentPrincipalId", "HumanPrincipalId" },
            unique: true,
            filter: "\"AgentHumanLinkStatus\" IN (1, 2)");

        migrationBuilder.CreateIndex(
            name: "IX_credentials_CredentialType_Handle",
            schema: "identity",
            table: "credentials",
            columns: new[] { "CredentialType", "Handle" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_credentials_PrincipalId",
            schema: "identity",
            table: "credentials",
            column: "PrincipalId");

        migrationBuilder.CreateIndex(
            name: "IX_credit_debits_PrincipalId",
            schema: "payments",
            table: "credit_debits",
            column: "PrincipalId");

        migrationBuilder.CreateIndex(
            name: "IX_credit_receipts_PrincipalId",
            schema: "payments",
            table: "credit_receipts",
            column: "PrincipalId");

        migrationBuilder.CreateIndex(
            name: "IX_feedback_attachments_FeedbackItemId",
            schema: "feedback",
            table: "feedback_attachments",
            column: "FeedbackItemId");

        migrationBuilder.CreateIndex(
            name: "IX_feedback_attachments_OwnerPrincipalId",
            schema: "feedback",
            table: "feedback_attachments",
            column: "OwnerPrincipalId");

        migrationBuilder.CreateIndex(
            name: "IX_feedback_items_FeedbackStatus_FiledAt",
            schema: "feedback",
            table: "feedback_items",
            columns: new[] { "FeedbackStatus", "FiledAt" });

        migrationBuilder.CreateIndex(
            name: "IX_feedback_items_LastActivityAt",
            schema: "feedback",
            table: "feedback_items",
            column: "LastActivityAt");

        migrationBuilder.CreateIndex(
            name: "IX_feedback_items_OwnerPrincipalId",
            schema: "feedback",
            table: "feedback_items",
            column: "OwnerPrincipalId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "agent_links",
            schema: "agent_links");

        migrationBuilder.DropTable(
            name: "consumed_payment_references",
            schema: "payments");

        migrationBuilder.DropTable(
            name: "credentials",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "credit_balances",
            schema: "payments");

        migrationBuilder.DropTable(
            name: "credit_debits",
            schema: "payments");

        migrationBuilder.DropTable(
            name: "credit_receipts",
            schema: "payments");

        migrationBuilder.DropTable(
            name: "feedback_activity",
            schema: "feedback");

        migrationBuilder.DropTable(
            name: "feedback_attachment_bytes",
            schema: "feedback");

        migrationBuilder.DropTable(
            name: "feedback_attachments",
            schema: "feedback");

        migrationBuilder.DropTable(
            name: "keys",
            schema: "data_protection");

        migrationBuilder.DropTable(
            name: "principal_agent_scopes",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "principal_roles",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "principals",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "profile_avatars",
            schema: "profiles");

        migrationBuilder.DropTable(
            name: "protected_secrets",
            schema: "secrets");

        migrationBuilder.DropTable(
            name: "role_agent_scopes",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "role_permissions",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "site_settings",
            schema: "identity");

        migrationBuilder.DropTable(
            name: "feedback_items",
            schema: "feedback");

        migrationBuilder.DropTable(
            name: "profiles",
            schema: "profiles");

        migrationBuilder.DropTable(
            name: "roles",
            schema: "identity");
    }
}
