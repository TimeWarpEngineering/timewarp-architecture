using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeWarp.Architecture.Persistence.Migrations;

/// <inheritdoc />
public partial class _20270101222649_AdminJobsPermissions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            schema: "identity",
            table: "role_permissions",
            columns: new[] { "PermissionId", "RoleId" },
            values: new object[] { "admin.jobs.manage", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") });
        migrationBuilder.InsertData(
            schema: "identity",
            table: "role_permissions",
            columns: new[] { "PermissionId", "RoleId" },
            values: new object[] { "admin.jobs.read", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            schema: "identity",
            table: "role_permissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { "admin.jobs.manage", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") });

        migrationBuilder.DeleteData(
            schema: "identity",
            table: "role_permissions",
            keyColumns: new[] { "PermissionId", "RoleId" },
            keyValues: new object[] { "admin.jobs.read", new Guid("834b9073-d5ff-40b3-938a-968c23fa76cc") });
    }
}
