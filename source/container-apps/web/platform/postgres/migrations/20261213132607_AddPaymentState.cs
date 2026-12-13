using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeWarp.Architecture.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261213132607_AddPaymentState : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "payments");

        migrationBuilder.CreateTable(
            name: "consumed_payment_references",
            schema: "payments",
            columns: table => new
            {
                Reference = table.Column<string>(type: "text", nullable: false),
                Method = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                ConsumedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_consumed_payment_references", x => x.Reference);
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
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "consumed_payment_references",
            schema: "payments");

        migrationBuilder.DropTable(
            name: "credit_balances",
            schema: "payments");

        migrationBuilder.DropTable(
            name: "credit_debits",
            schema: "payments");

        migrationBuilder.DropTable(
            name: "credit_receipts",
            schema: "payments");
    }
}
