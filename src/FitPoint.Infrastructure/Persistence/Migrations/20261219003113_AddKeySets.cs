using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitPoint.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddKeySets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "KeySets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    CertificatesValidUntil = table.Column<long>(type: "INTEGER", nullable: false),
                    EncryptionPublicJwk = table.Column<string>(type: "TEXT", nullable: false),
                    EncryptionCertificatePem = table.Column<string>(type: "TEXT", nullable: false),
                    ProtectedDecryptionJwk = table.Column<byte[]>(type: "BLOB", nullable: false),
                    SignaturePublicJwk = table.Column<string>(type: "TEXT", nullable: false),
                    SignatureCertificatePem = table.Column<string>(type: "TEXT", nullable: false),
                    ProtectedSignatureJwk = table.Column<byte[]>(type: "BLOB", nullable: false),
                    CreatedAt = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KeySets", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KeySets");
        }
    }
}
