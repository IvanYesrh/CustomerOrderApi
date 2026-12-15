using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomerOrderApi.Migrations;

/// <inheritdoc />
public partial class _20261119150445_Chat : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ChatMessages",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ClientMessageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                FromUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                FromUsername = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ToUserId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                ToUsername = table.Column<string>(type: "nvarchar(max)", nullable: true),
                GroupName = table.Column<string>(type: "nvarchar(450)", nullable: true),
                Text = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                SentAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                IsRead = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ChatMessages", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ChatMessages_FromUserId_SentAt",
            table: "ChatMessages",
            columns: new[] { "FromUserId", "SentAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ChatMessages_GroupName_SentAt",
            table: "ChatMessages",
            columns: new[] { "GroupName", "SentAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ChatMessages_ToUserId_SentAt",
            table: "ChatMessages",
            columns: new[] { "ToUserId", "SentAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ChatMessages");
    }
}
