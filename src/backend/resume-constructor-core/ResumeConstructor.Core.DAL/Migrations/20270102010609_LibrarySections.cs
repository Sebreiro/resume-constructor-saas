using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ResumeConstructor.Core.DAL.Migrations
{
    /// <inheritdoc />
    public partial class LibrarySections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "certification_expires",
                table: "library_item",
                type: "TEXT",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "certification_issued",
                table: "library_item",
                type: "TEXT",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "certification_issuer",
                table: "library_item",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "certification_link",
                table: "library_item",
                type: "TEXT",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "certification_name",
                table: "library_item",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "custom_item_end",
                table: "library_item",
                type: "TEXT",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "custom_item_start",
                table: "library_item",
                type: "TEXT",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "custom_item_subtitle",
                table: "library_item",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "custom_item_text",
                table: "library_item",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "custom_item_title",
                table: "library_item",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "custom_section_title",
                table: "library_item",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "education_end",
                table: "library_item",
                type: "TEXT",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "education_institution",
                table: "library_item",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "education_location",
                table: "library_item",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "education_qualification",
                table: "library_item",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "education_start",
                table: "library_item",
                type: "TEXT",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "education_text",
                table: "library_item",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "project_end",
                table: "library_item",
                type: "TEXT",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "project_link",
                table: "library_item",
                type: "TEXT",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "project_name",
                table: "library_item",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "project_start",
                table: "library_item",
                type: "TEXT",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "project_text",
                table: "library_item",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "skill_group_name",
                table: "library_item",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "skill_name",
                table: "library_item",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "spoken_language_level",
                table: "library_item",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "spoken_language_name",
                table: "library_item",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "summary_label",
                table: "library_item",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "summary_text",
                table: "library_item",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Written by hand, which record 0004 allows in this body. EF Core scaffolds only the dropped columns. The
            // items of the kinds this migration brings would stay without their values, and neither the build before it
            // nor this one after a new way up could read a library that holds one. An item names its parent by a key
            // that deletes nothing by itself, so the skills (7) and the custom items (13) go before the skill groups (6)
            // and the custom sections (12). An entry of the change log names its item by no key, so the log stays whole.
            foreach (int kind in new[] { 7, 13, 5, 6, 8, 9, 10, 11, 12 })
            {
                migrationBuilder.DeleteData(
                    table: "library_item",
                    keyColumn: "kind",
                    keyColumnType: "INTEGER",
                    keyValue: kind);
            }

            migrationBuilder.DropColumn(
                name: "certification_expires",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "certification_issued",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "certification_issuer",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "certification_link",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "certification_name",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "custom_item_end",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "custom_item_start",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "custom_item_subtitle",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "custom_item_text",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "custom_item_title",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "custom_section_title",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "education_end",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "education_institution",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "education_location",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "education_qualification",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "education_start",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "education_text",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "project_end",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "project_link",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "project_name",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "project_start",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "project_text",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "skill_group_name",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "skill_name",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "spoken_language_level",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "spoken_language_name",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "summary_label",
                table: "library_item");

            migrationBuilder.DropColumn(
                name: "summary_text",
                table: "library_item");
        }
    }
}
