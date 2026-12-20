using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitPoint.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMessageRecipient : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RecipientDestinationId",
                table: "Messages",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RecipientDestinationId",
                table: "Messages");
        }
    }
}
