using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable


namespace TimeWarp.Architecture.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261223154415_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "agent_links");

        migrationBuilder.EnsureSchema(
            name: "payments");

        migrationBuilder.EnsureSchema(
            name: "identity");

        migrationBuilder.EnsureSchema(
            name: "feedback");

        migrationBuilder.EnsureSchema(
            name: "data_protection");

        migrationBuilder.EnsureSchema(
            name: "profiles");

        migrationBuilder.EnsureSchema(
            name: "secrets");

        migrationBuilder.CreateTable(
            name: "agent_links",
            schema: "agent_links",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                AgentPrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                HumanPrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                AgentHumanLinkStatus = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                GrantsAllPermissions = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                GrantedPermissionIds = table.Column<string>(type: "jsonb", nullable: false, defaultValueSql: "'[]'::jsonb"),
                GrantExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                LastDelegatedUseAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Version = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_agent_links", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "consumed_payment_references",
            schema: "payments",
            columns: table => new
            {
                Reference = table.Column<string>(type: "text", nullable: false),
                Method = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                ConsumeId = table.Column<Guid>(type: "uuid", nullable: true),
                ConsumedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_consumed_payment_references", x => x.Reference);
            });

        migrationBuilder.CreateTable(
            name: "credentials",
            schema: "identity",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                RegisteredAuthenticatorAttachment = table.Column<int>(type: "integer", nullable: false),
                RegisteredBrowser = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                RegisteredOs = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                PrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                CredentialType = table.Column<int>(type: "integer", nullable: false),
                Handle = table.Column<byte[]>(type: "bytea", nullable: false),
                PublicMaterial = table.Column<byte[]>(type: "bytea", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Label = table.Column<string>(type: "text", nullable: true),
                Nickname = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                LastUsedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                AccountHint = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                Version = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_credentials", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "credit_balances",
            schema: "payments",
            columns: table => new
            {
                PrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                Balance = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_credit_balances", x => x.PrincipalId);
                table.CheckConstraint("CK_credit_balances_Balance_not_negative", "\"Balance\" >= 0");
            });

        migrationBuilder.CreateTable(
            name: "credit_debits",
            schema: "payments",
            columns: table => new
            {
                OperationId = table.Column<string>(type: "text", nullable: false),
                PrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                Amount = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                DebitedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_credit_debits", x => x.OperationId);
            });

        migrationBuilder.CreateTable(
            name: "credit_receipts",
            schema: "payments",
            columns: table => new
            {
                ReceiptId = table.Column<string>(type: "text", nullable: false),
                PrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                Amount = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                CreditedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_credit_receipts", x => x.ReceiptId);
            });

        migrationBuilder.CreateTable(
            name: "feedback_attachment_bytes",
            schema: "feedback",
            columns: table => new
            {
                StorageKey = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                Content = table.Column<byte[]>(type: "bytea", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_feedback_attachment_bytes", x => x.StorageKey);
            });

        migrationBuilder.CreateTable(
            name: "feedback_items",
            schema: "feedback",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                OwnerPrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                FeedbackKind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Body = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                FiledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                AppVersion = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                PagePath = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                FeedbackStatus = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                FeedbackSeverity = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "Unset"),
                LastActivityAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                FiledByAgentPrincipalId = table.Column<Guid>(type: "uuid", nullable: true),
                Version = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_feedback_items", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "keys",
            schema: "data_protection",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                FriendlyName = table.Column<string>(type: "text", nullable: true),
                Xml = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_keys", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "principal_agent_scopes",
            schema: "identity",
            columns: table => new
            {
                PrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                Scope = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_principal_agent_scopes", x => new { x.PrincipalId, x.Scope });
            });

        migrationBuilder.CreateTable(
            name: "principal_roles",
            schema: "identity",
            columns: table => new
            {
                PrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                RoleId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_principal_roles", x => new { x.PrincipalId, x.RoleId });
            });

        migrationBuilder.CreateTable(
            name: "principals",
            schema: "identity",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PrincipalKind = table.Column<int>(type: "integer", nullable: false),
                TrustTier = table.Column<int>(type: "integer", nullable: false),
                IsQuarantined = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                DisplayName = table.Column<string>(type: "text", nullable: true),
                MergedIntoPrincipalId = table.Column<Guid>(type: "uuid", nullable: true),
                Version = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_principals", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "profiles",
            schema: "profiles",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                DisplayName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                Language = table.Column<string>(type: "text", nullable: false),
                Region = table.Column<string>(type: "text", nullable: false),
                Theme = table.Column<string>(type: "text", nullable: false),
                Notifications = table.Column<bool>(type: "boolean", nullable: false),
                Version = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_profiles", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "protected_secrets",
            schema: "secrets",
            columns: table => new
            {
                Name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                Purpose = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                Ciphertext = table.Column<string>(type: "text", nullable: false),
                Suffix = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                SetAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                SetByPrincipalId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_protected_secrets", x => x.Name);
            });

        migrationBuilder.CreateTable(
            name: "roles",
            schema: "identity",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                Description = table.Column<string>(type: "text", nullable: false),
                Version = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_roles", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "site_settings",
            schema: "identity",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                EntraSignInEnabled = table.Column<bool>(type: "boolean", nullable: false),
                EntraAllowBootstrap = table.Column<bool>(type: "boolean", nullable: false),
                PasskeyPromptMode = table.Column<int>(type: "integer", nullable: false),
                AssistantName = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                EntraTenantAcceptanceMode = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                EntraAcceptedTenants = table.Column<string>(type: "jsonb", nullable: false, defaultValueSql: "'[]'::jsonb"),
                EntraTenantAcceptanceInitialized = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                AiByokMode = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                PasskeyAudience = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                AuthenticationSetupIntendedItemIds = table.Column<string>(type: "jsonb", nullable: false, defaultValueSql: "'[]'::jsonb"),
                AssistantScopeMode = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                ScopeInstructions = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false, defaultValue: ""),
                AssistantEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                Version = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_site_settings", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "feedback_activity",
            schema: "feedback",
            columns: table => new
            {
                Sequence = table.Column<int>(type: "integer", nullable: false),
                FeedbackItemId = table.Column<Guid>(type: "uuid", nullable: false),
                FeedbackActivityKind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                AuthorPrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                Body = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                FromFeedbackStatus = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                ToFeedbackStatus = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                FromFeedbackSeverity = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                ToFeedbackSeverity = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ActingAgentPrincipalId = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_feedback_activity", x => new { x.FeedbackItemId, x.Sequence });
                table.ForeignKey(
                    name: "FK_feedback_activity_feedback_items_FeedbackItemId",
                    column: x => x.FeedbackItemId,
                    principalSchema: "feedback",
                    principalTable: "feedback_items",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "feedback_attachments",
            schema: "feedback",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                OwnerPrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                FeedbackItemId = table.Column<Guid>(type: "uuid", nullable: true),
                FileName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                ContentType = table.Column<string>(type: "character varying(127)", maxLength: 127, nullable: false),
                Size = table.Column<long>(type: "bigint", nullable: false),
                StorageKey = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                UploadedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Version = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_feedback_attachments", x => x.Id);
                table.ForeignKey(
                    name: "FK_feedback_attachments_feedback_items_FeedbackItemId",
                    column: x => x.FeedbackItemId,
                    principalSchema: "feedback",
                    principalTable: "feedback_items",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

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

        migrationBuilder.CreateTable(
            name: "role_agent_scopes",
            schema: "identity",
            columns: table => new
            {
                Scope = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                RoleId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_role_agent_scopes", x => new { x.RoleId, x.Scope });
                table.ForeignKey(
                    name: "FK_role_agent_scopes_roles_RoleId",
                    column: x => x.RoleId,
                    principalSchema: "identity",
                    principalTable: "roles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "role_permissions",
            schema: "identity",
            columns: table => new
            {
                PermissionId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                RoleId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_role_permissions", x => new { x.RoleId, x.PermissionId });
                table.ForeignKey(
                    name: "FK_role_permissions_roles_RoleId",
                    column: x => x.RoleId,
                    principalSchema: "identity",
                    principalTable: "roles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        SeedAndCreateIndexes(migrationBuilder);
    }
}
