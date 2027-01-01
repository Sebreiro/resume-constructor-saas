using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ResumeConstructor.Core.DAL.Migrations
{
    /// <inheritdoc />
    public partial class Library : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "change_set",
                columns: table => new
                {
                    account_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    scope = table.Column<int>(type: "INTEGER", nullable: false),
                    scope_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    number = table.Column<int>(type: "INTEGER", nullable: false),
                    action = table.Column<int>(type: "INTEGER", nullable: false),
                    created_at = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_change_set", x => new { x.account_id, x.id });
                    table.ForeignKey(
                        name: "fk_change_set_account_account_id",
                        column: x => x.account_id,
                        principalTable: "account",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "library",
                columns: table => new
                {
                    account_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    revision = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_library", x => x.account_id);
                    table.ForeignKey(
                        name: "fk_library_account_account_id",
                        column: x => x.account_id,
                        principalTable: "account",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "library_item",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    account_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    kind = table.Column<int>(type: "INTEGER", nullable: false),
                    parent_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    position = table.Column<int>(type: "INTEGER", nullable: false),
                    version = table.Column<int>(type: "INTEGER", nullable: false),
                    created_at = table.Column<long>(type: "INTEGER", nullable: false),
                    deleted_at = table.Column<long>(type: "INTEGER", nullable: true),
                    language = table.Column<string>(type: "TEXT", maxLength: 16, nullable: true),
                    bullet_text = table.Column<string>(type: "TEXT", nullable: true),
                    contact_type = table.Column<int>(type: "INTEGER", nullable: true),
                    contact_value = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    contact_label = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    company = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    job_description = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    role_title = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    role_start = table.Column<string>(type: "TEXT", maxLength: 7, nullable: true),
                    role_end = table.Column<string>(type: "TEXT", maxLength: 7, nullable: true),
                    role_location = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_library_item", x => new { x.account_id, x.id });
                    table.ForeignKey(
                        name: "fk_library_item_account_account_id",
                        column: x => x.account_id,
                        principalTable: "account",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_library_item_library_item_account_id_parent_id",
                        columns: x => new { x.account_id, x.parent_id },
                        principalTable: "library_item",
                        principalColumns: new[] { "account_id", "id" });
                });

            migrationBuilder.CreateTable(
                name: "profile",
                columns: table => new
                {
                    account_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    full_name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    location = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    version = table.Column<int>(type: "INTEGER", nullable: false),
                    language = table.Column<string>(type: "TEXT", maxLength: 16, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_profile", x => x.account_id);
                    table.ForeignKey(
                        name: "fk_profile_account_account_id",
                        column: x => x.account_id,
                        principalTable: "account",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "change_entry",
                columns: table => new
                {
                    account_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    change_set_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    kind = table.Column<int>(type: "INTEGER", nullable: false),
                    item_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    before = table.Column<string>(type: "TEXT", nullable: true),
                    after = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_change_entry", x => new { x.account_id, x.change_set_id, x.kind, x.item_id });
                    table.ForeignKey(
                        name: "fk_change_entry_account_account_id",
                        column: x => x.account_id,
                        principalTable: "account",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_change_entry_change_set_account_id_change_set_id",
                        columns: x => new { x.account_id, x.change_set_id },
                        principalTable: "change_set",
                        principalColumns: new[] { "account_id", "id" });
                });

            migrationBuilder.CreateIndex(
                name: "ix_change_set_account_id_scope_scope_id_number",
                table: "change_set",
                columns: new[] { "account_id", "scope", "scope_id", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_library_item_account_id_parent_id",
                table: "library_item",
                columns: new[] { "account_id", "parent_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "change_entry");

            migrationBuilder.DropTable(
                name: "library");

            migrationBuilder.DropTable(
                name: "library_item");

            migrationBuilder.DropTable(
                name: "profile");

            migrationBuilder.DropTable(
                name: "change_set");
        }
    }
}
