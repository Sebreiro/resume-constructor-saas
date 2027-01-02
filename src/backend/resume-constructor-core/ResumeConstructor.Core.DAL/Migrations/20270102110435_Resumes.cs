using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ResumeConstructor.Core.DAL.Migrations
{
    /// <inheritdoc />
    public partial class Resumes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "resume",
                columns: table => new
                {
                    account_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    version = table.Column<int>(type: "INTEGER", nullable: false),
                    created_at = table.Column<long>(type: "INTEGER", nullable: false),
                    deleted_at = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_resume", x => new { x.account_id, x.id });
                    table.ForeignKey(
                        name: "fk_resume_account_account_id",
                        column: x => x.account_id,
                        principalTable: "account",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "resume_item",
                columns: table => new
                {
                    account_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    resume_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    item_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    is_shown = table.Column<bool>(type: "INTEGER", nullable: true),
                    position = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_resume_item", x => new { x.account_id, x.id });
                    table.ForeignKey(
                        name: "fk_resume_item_account_account_id",
                        column: x => x.account_id,
                        principalTable: "account",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_resume_item_library_item_account_id_item_id",
                        columns: x => new { x.account_id, x.item_id },
                        principalTable: "library_item",
                        principalColumns: new[] { "account_id", "id" });
                    table.ForeignKey(
                        name: "fk_resume_item_resume_account_id_resume_id",
                        columns: x => new { x.account_id, x.resume_id },
                        principalTable: "resume",
                        principalColumns: new[] { "account_id", "id" });
                });

            migrationBuilder.CreateTable(
                name: "resume_revision",
                columns: table => new
                {
                    account_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    resume_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    revision = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_resume_revision", x => new { x.account_id, x.resume_id });
                    table.ForeignKey(
                        name: "fk_resume_revision_account_account_id",
                        column: x => x.account_id,
                        principalTable: "account",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_resume_revision_resume_account_id_resume_id",
                        columns: x => new { x.account_id, x.resume_id },
                        principalTable: "resume",
                        principalColumns: new[] { "account_id", "id" });
                });

            migrationBuilder.CreateTable(
                name: "resume_section",
                columns: table => new
                {
                    account_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    resume_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    section = table.Column<int>(type: "INTEGER", nullable: false),
                    position = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_resume_section", x => new { x.account_id, x.id });
                    table.ForeignKey(
                        name: "fk_resume_section_account_account_id",
                        column: x => x.account_id,
                        principalTable: "account",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_resume_section_resume_account_id_resume_id",
                        columns: x => new { x.account_id, x.resume_id },
                        principalTable: "resume",
                        principalColumns: new[] { "account_id", "id" });
                });

            migrationBuilder.CreateIndex(
                name: "ix_resume_item_account_id_item_id",
                table: "resume_item",
                columns: new[] { "account_id", "item_id" });

            migrationBuilder.CreateIndex(
                name: "ix_resume_item_account_id_resume_id_item_id",
                table: "resume_item",
                columns: new[] { "account_id", "resume_id", "item_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_resume_section_account_id_resume_id_section",
                table: "resume_section",
                columns: new[] { "account_id", "resume_id", "section" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "resume_item");

            migrationBuilder.DropTable(
                name: "resume_revision");

            migrationBuilder.DropTable(
                name: "resume_section");

            migrationBuilder.DropTable(
                name: "resume");
        }
    }
}
