using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitPoint.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMessageTypesAndBusinessMessages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MessageTypes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    ServiceIdentifier = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    ServiceName = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Format = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    SchemaUri = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    SchemaContent = table.Column<string>(type: "TEXT", nullable: true),
                    SchemaLoadedAt = table.Column<long>(type: "INTEGER", nullable: true),
                    Description = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MessageTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BusinessMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    MessageTypeId = table.Column<Guid>(type: "TEXT", nullable: true),
                    Format = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    Content = table.Column<string>(type: "TEXT", nullable: false),
                    OriginalContent = table.Column<string>(type: "TEXT", nullable: true),
                    OriginalFileName = table.Column<string>(type: "TEXT", maxLength: 260, nullable: true),
                    CreatedAt = table.Column<long>(type: "INTEGER", nullable: false),
                    UpdatedAt = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BusinessMessages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BusinessMessages_MessageTypes_MessageTypeId",
                        column: x => x.MessageTypeId,
                        principalTable: "MessageTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BusinessMessages_MessageTypeId",
                table: "BusinessMessages",
                column: "MessageTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_BusinessMessages_Name",
                table: "BusinessMessages",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_MessageTypes_Name",
                table: "MessageTypes",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BusinessMessages");

            migrationBuilder.DropTable(
                name: "MessageTypes");
        }
    }
}
