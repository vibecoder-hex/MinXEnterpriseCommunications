using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MinXEnterpriseCommunications.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261217184608_AddChatName : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "name",
            table: "chat",
            type: "character varying(256)",
            maxLength: 256,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "name",
            table: "chat");
    }
}
