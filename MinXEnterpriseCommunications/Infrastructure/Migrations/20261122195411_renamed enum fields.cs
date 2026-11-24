using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MinXEnterpriseCommunications.Migrations;

/// <inheritdoc />
public partial class _20261122195411_renamedenumfields : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "Status",
            table: "user",
            newName: "status");

        migrationBuilder.RenameColumn(
            name: "Role",
            table: "user",
            newName: "role");

        migrationBuilder.RenameColumn(
            name: "Status",
            table: "message",
            newName: "status");

        migrationBuilder.RenameColumn(
            name: "Type",
            table: "chat",
            newName: "type");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "status",
            table: "user",
            newName: "Status");

        migrationBuilder.RenameColumn(
            name: "role",
            table: "user",
            newName: "Role");

        migrationBuilder.RenameColumn(
            name: "status",
            table: "message",
            newName: "Status");

        migrationBuilder.RenameColumn(
            name: "type",
            table: "chat",
            newName: "Type");
    }
}
