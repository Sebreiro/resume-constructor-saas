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
