using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MinXEnterpriseCommunications.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261217193444_AddContactOwner : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "owner_uuid",
            table: "contact",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "idx_unq_contact_owner_user",
            table: "contact",
            columns: new[] { "owner_uuid", "user_uuid" },
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "fk_contact_owner",
            table: "contact",
            column: "owner_uuid",
            principalTable: "user",
            principalColumn: "user_uuid",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_contact_owner",
            table: "contact");

        migrationBuilder.DropIndex(
            name: "idx_unq_contact_owner_user",
            table: "contact");

        migrationBuilder.DropColumn(
            name: "owner_uuid",
            table: "contact");
    }
}
