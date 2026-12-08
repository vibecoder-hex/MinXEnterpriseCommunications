using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MinXEnterpriseCommunications.Migrations;

/// <inheritdoc />
public partial class _20261207215407_DropRedundantChatMemberUserIndex : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "fki_fk_chat_member_user",
            table: "chat_member");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "fki_fk_chat_member_user",
            table: "chat_member",
            column: "user_uuid");
    }
}
