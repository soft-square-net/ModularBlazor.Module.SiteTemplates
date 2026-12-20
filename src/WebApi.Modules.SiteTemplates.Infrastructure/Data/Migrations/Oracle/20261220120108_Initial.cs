using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace soft.square.net.WebApi.Modules.SiteTemplates.Infrastructure.Data.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "sitetemplates_documents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    Version = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Document = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    UpdatedBy = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sitetemplates_documents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "sitetemplates_integration_inbox",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Type = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    Source = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    ProcessedAt = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sitetemplates_integration_inbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "sitetemplates_integration_outbox",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Type = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    Envelope = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    Attempts = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    LastError = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sitetemplates_integration_outbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "sitetemplates_document_versions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TenantId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    DocumentId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Number = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Document = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    SavedBy = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: false),
                    SavedAt = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    Comment = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sitetemplates_document_versions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sitetemplates_document_versions_sitetemplates_documents_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "sitetemplates_documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_sitetemplates_document_versions_DocumentId",
                table: "sitetemplates_document_versions",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_sitetemplates_document_versions_TenantId",
                table: "sitetemplates_document_versions",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_sitetemplates_document_versions_TenantId_Number",
                table: "sitetemplates_document_versions",
                columns: new[] { "TenantId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sitetemplates_documents_TenantId",
                table: "sitetemplates_documents",
                column: "TenantId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sitetemplates_integration_inbox_ProcessedAt",
                table: "sitetemplates_integration_inbox",
                column: "ProcessedAt");

            migrationBuilder.CreateIndex(
                name: "IX_sitetemplates_integration_outbox_SentAt_OccurredAt",
                table: "sitetemplates_integration_outbox",
                columns: new[] { "SentAt", "OccurredAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sitetemplates_document_versions");

            migrationBuilder.DropTable(
                name: "sitetemplates_integration_inbox");

            migrationBuilder.DropTable(
                name: "sitetemplates_integration_outbox");

            migrationBuilder.DropTable(
                name: "sitetemplates_documents");
        }
    }
}
