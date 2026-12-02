using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MinXEnterpriseCommunications.Domain.Enums;

#nullable disable

namespace MinXEnterpriseCommunications.Migrations;

/// <inheritdoc />
public partial class _20261201190408_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:chat_type", "private,public")
            .Annotation("Npgsql:Enum:message_status", "delivered,read,sent")
            .Annotation("Npgsql:Enum:user_role", "admin,user")
            .Annotation("Npgsql:Enum:user_status", "blocked,offline,online");

        migrationBuilder.CreateTable(
            name: "chat",
            columns: table => new
            {
                chat_uuid = table.Column<Guid>(type: "uuid", nullable: false),
                creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                media_url = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                type = table.Column<ChatType>(type: "chat_type", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("chat_pkey", x => x.chat_uuid);
            });

        migrationBuilder.CreateTable(
            name: "user",
            columns: table => new
            {
                user_uuid = table.Column<Guid>(type: "uuid", nullable: false),
                username = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                email = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                role = table.Column<UserRole>(type: "user_role", nullable: false),
                status = table.Column<UserStatus>(type: "user_status", nullable: false),
                phone_number = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                password_hash = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                register_date = table.Column<DateOnly>(type: "date", nullable: false),
                media_url = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("user_pkey", x => x.user_uuid);
            });

        migrationBuilder.CreateTable(
            name: "chat_member",
            columns: table => new
            {
                chat_member_uuid = table.Column<Guid>(type: "uuid", nullable: false),
                user_uuid = table.Column<Guid>(type: "uuid", nullable: false),
                chat_uuid = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("chat_member_pkey", x => x.chat_member_uuid);
                table.ForeignKey(
                    name: "fk_chat_member_chat",
                    column: x => x.chat_uuid,
                    principalTable: "chat",
                    principalColumn: "chat_uuid");
                table.ForeignKey(
                    name: "fk_chat_member_user",
                    column: x => x.user_uuid,
                    principalTable: "user",
                    principalColumn: "user_uuid");
            });

        migrationBuilder.CreateTable(
            name: "message",
            columns: table => new
            {
                message_uuid = table.Column<Guid>(type: "uuid", nullable: false),
                text = table.Column<string>(type: "text", nullable: false),
                status = table.Column<MessageStatus>(type: "message_status", nullable: false),
                media_url = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                sending_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                sender_uuid = table.Column<Guid>(type: "uuid", nullable: false),
                chat_uuid = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("message_pkey", x => x.message_uuid);
                table.ForeignKey(
                    name: "fk_message_chat",
                    column: x => x.chat_uuid,
                    principalTable: "chat",
                    principalColumn: "chat_uuid",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_message_user",
                    column: x => x.sender_uuid,
                    principalTable: "user",
                    principalColumn: "user_uuid");
            });

        migrationBuilder.CreateIndex(
            name: "fki_fk_chat_member_user",
            table: "chat_member",
            column: "user_uuid");

        migrationBuilder.CreateIndex(
            name: "idx_uniq_chat_members",
            table: "chat_member",
            columns: new[] { "user_uuid", "chat_uuid" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_chat_member_chat_uuid",
            table: "chat_member",
            column: "chat_uuid");

        migrationBuilder.CreateIndex(
            name: "fki_fk_message_chat",
            table: "message",
            column: "chat_uuid");

        migrationBuilder.CreateIndex(
            name: "fki_fk_message_user",
            table: "message",
            column: "sender_uuid");

        migrationBuilder.CreateIndex(
            name: "idx_unq_email",
            table: "user",
            column: "email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "idx_unq_phone_number",
            table: "user",
            column: "phone_number",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "idx_unq_user",
            table: "user",
            columns: new[] { "username", "email", "phone_number" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "idx_user_unq_username",
            table: "user",
            column: "username",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "chat_member");

        migrationBuilder.DropTable(
            name: "message");

        migrationBuilder.DropTable(
            name: "chat");

        migrationBuilder.DropTable(
            name: "user");

        migrationBuilder.AlterDatabase()
            .OldAnnotation("Npgsql:Enum:chat_type", "private,public")
            .OldAnnotation("Npgsql:Enum:message_status", "delivered,read,sent")
            .OldAnnotation("Npgsql:Enum:user_role", "admin,user")
            .OldAnnotation("Npgsql:Enum:user_status", "blocked,offline,online");
    }
}
