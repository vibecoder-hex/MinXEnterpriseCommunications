using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MinXEnterpriseCommunications.Migrations;

/// <inheritdoc />
public partial class _20261126213358_AddBlockedUserStatus : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:chat_type", "private,public")
            .Annotation("Npgsql:Enum:message_status", "delivered,read,sent")
            .Annotation("Npgsql:Enum:user_role", "admin,user")
            .Annotation("Npgsql:Enum:user_status", "blocked,offline,online")
            .OldAnnotation("Npgsql:Enum:chat_type", "private,public")
            .OldAnnotation("Npgsql:Enum:message_status", "delivered,read,sent")
            .OldAnnotation("Npgsql:Enum:user_role", "admin,user")
            .OldAnnotation("Npgsql:Enum:user_status", "offline,online");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:chat_type", "private,public")
            .Annotation("Npgsql:Enum:message_status", "delivered,read,sent")
            .Annotation("Npgsql:Enum:user_role", "admin,user")
            .Annotation("Npgsql:Enum:user_status", "offline,online")
            .OldAnnotation("Npgsql:Enum:chat_type", "private,public")
            .OldAnnotation("Npgsql:Enum:message_status", "delivered,read,sent")
            .OldAnnotation("Npgsql:Enum:user_role", "admin,user")
            .OldAnnotation("Npgsql:Enum:user_status", "blocked,offline,online");
    }
}
