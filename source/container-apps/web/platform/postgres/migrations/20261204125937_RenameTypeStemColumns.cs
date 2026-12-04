using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeWarp.Architecture.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261204125937_RenameTypeStemColumns : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_credentials_Type_Handle",
            schema: "identity",
            table: "credentials");

        migrationBuilder.RenameColumn(
            name: "Kind",
            schema: "identity",
            table: "principals",
            newName: "PrincipalKind");

        migrationBuilder.RenameColumn(
            name: "Status",
            schema: "feedback",
            table: "feedback_items",
            newName: "FeedbackStatus");

        migrationBuilder.RenameColumn(
            name: "Severity",
            schema: "feedback",
            table: "feedback_items",
            newName: "FeedbackSeverity");

        migrationBuilder.RenameColumn(
            name: "Kind",
            schema: "feedback",
            table: "feedback_items",
            newName: "FeedbackKind");

        migrationBuilder.RenameIndex(
            name: "IX_feedback_items_Status_FiledAt",
            schema: "feedback",
            table: "feedback_items",
            newName: "IX_feedback_items_FeedbackStatus_FiledAt");

        migrationBuilder.RenameColumn(
            name: "ToStatus",
            schema: "feedback",
            table: "feedback_activity",
            newName: "ToFeedbackStatus");

        migrationBuilder.RenameColumn(
            name: "ToSeverity",
            schema: "feedback",
            table: "feedback_activity",
            newName: "ToFeedbackSeverity");

        migrationBuilder.RenameColumn(
            name: "Kind",
            schema: "feedback",
            table: "feedback_activity",
            newName: "FeedbackActivityKind");

        migrationBuilder.RenameColumn(
            name: "FromStatus",
            schema: "feedback",
            table: "feedback_activity",
            newName: "FromFeedbackStatus");

        migrationBuilder.RenameColumn(
            name: "FromSeverity",
            schema: "feedback",
            table: "feedback_activity",
            newName: "FromFeedbackSeverity");

        migrationBuilder.RenameColumn(
            name: "Type",
            schema: "identity",
            table: "credentials",
            newName: "CredentialType");

        migrationBuilder.RenameColumn(
            name: "RegisteredAttachment",
            schema: "identity",
            table: "credentials",
            newName: "RegisteredAuthenticatorAttachment");

        migrationBuilder.RenameColumn(
            name: "Status",
            schema: "agent_links",
            table: "agent_links",
            newName: "AgentHumanLinkStatus");

        migrationBuilder.CreateIndex(
            name: "IX_credentials_CredentialType_Handle",
            schema: "identity",
            table: "credentials",
            columns: new[] { "CredentialType", "Handle" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_credentials_CredentialType_Handle",
            schema: "identity",
            table: "credentials");

        migrationBuilder.RenameColumn(
            name: "PrincipalKind",
            schema: "identity",
            table: "principals",
            newName: "Kind");

        migrationBuilder.RenameColumn(
            name: "FeedbackStatus",
            schema: "feedback",
            table: "feedback_items",
            newName: "Status");

        migrationBuilder.RenameColumn(
            name: "FeedbackSeverity",
            schema: "feedback",
            table: "feedback_items",
            newName: "Severity");

        migrationBuilder.RenameColumn(
            name: "FeedbackKind",
            schema: "feedback",
            table: "feedback_items",
            newName: "Kind");

        migrationBuilder.RenameIndex(
            name: "IX_feedback_items_FeedbackStatus_FiledAt",
            schema: "feedback",
            table: "feedback_items",
            newName: "IX_feedback_items_Status_FiledAt");

        migrationBuilder.RenameColumn(
            name: "ToFeedbackStatus",
            schema: "feedback",
            table: "feedback_activity",
            newName: "ToStatus");

        migrationBuilder.RenameColumn(
            name: "ToFeedbackSeverity",
            schema: "feedback",
            table: "feedback_activity",
            newName: "ToSeverity");

        migrationBuilder.RenameColumn(
            name: "FromFeedbackStatus",
            schema: "feedback",
            table: "feedback_activity",
            newName: "FromStatus");

        migrationBuilder.RenameColumn(
            name: "FromFeedbackSeverity",
            schema: "feedback",
            table: "feedback_activity",
            newName: "FromSeverity");

        migrationBuilder.RenameColumn(
            name: "FeedbackActivityKind",
            schema: "feedback",
            table: "feedback_activity",
            newName: "Kind");

        migrationBuilder.RenameColumn(
            name: "CredentialType",
            schema: "identity",
            table: "credentials",
            newName: "Type");

        migrationBuilder.RenameColumn(
            name: "RegisteredAuthenticatorAttachment",
            schema: "identity",
            table: "credentials",
            newName: "RegisteredAttachment");

        migrationBuilder.RenameColumn(
            name: "AgentHumanLinkStatus",
            schema: "agent_links",
            table: "agent_links",
            newName: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_credentials_Type_Handle",
            schema: "identity",
            table: "credentials",
            columns: new[] { "Type", "Handle" },
            unique: true);
    }
}
