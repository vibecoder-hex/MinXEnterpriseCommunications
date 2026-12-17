using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MinXEnterpriseCommunications.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261217192102_AddContact : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "contact",
            columns: table => new
            {
                contact_uuid = table.Column<Guid>(type: "uuid", nullable: false),
                user_uuid = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("contact_pkey", x => x.contact_uuid);
                table.ForeignKey(
                    name: "fk_contact_user",
                    column: x => x.user_uuid,
                    principalTable: "user",
                    principalColumn: "user_uuid");
            });

        migrationBuilder.CreateIndex(
            name: "fki_fk_contact_user",
            table: "contact",
            column: "user_uuid");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "contact");
    }
}
