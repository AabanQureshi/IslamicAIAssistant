using IslamCopilot.Server.Data.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IslamCopilot.Server.Data.Migrations
{
    [DbContext(typeof(IslamCopilotDbContext))]
    [Migration("20260810120000_AddHadithProgressColumns")]
    public partial class AddHadithProgressColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "HadithBookId",
                table: "ReadingProgress",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "HadithChapterId",
                table: "ReadingProgress",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HadithNumber",
                table: "ReadingProgress",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HadithNumber",
                table: "ReadingProgress");

            migrationBuilder.DropColumn(
                name: "HadithChapterId",
                table: "ReadingProgress");

            migrationBuilder.DropColumn(
                name: "HadithBookId",
                table: "ReadingProgress");
        }
    }
}
