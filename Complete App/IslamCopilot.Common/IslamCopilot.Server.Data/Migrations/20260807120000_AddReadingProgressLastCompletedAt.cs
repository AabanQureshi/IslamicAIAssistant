using IslamCopilot.Server.Data.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IslamCopilot.Server.Data.Migrations
{
    [DbContext(typeof(IslamCopilotDbContext))]
    [Migration("20260807120000_AddReadingProgressLastCompletedAt")]
    public partial class AddReadingProgressLastCompletedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastCompletedAt",
                table: "ReadingProgress",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastCompletedAt",
                table: "ReadingProgress");
        }
    }
}
