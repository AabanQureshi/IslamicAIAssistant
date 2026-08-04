using Microsoft.EntityFrameworkCore.Migrations;
using Pgvector;

#nullable disable

namespace IslamCopilot.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddNemotron1024Ivfflat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Vector>(
                name: "vector",
                table: "embedding",
                type: "vector(1024)",
                maxLength: 1024,
                nullable: false,
                oldClrType: typeof(Vector),
                oldType: "vector(4096)",
                oldMaxLength: 4096);

            migrationBuilder.CreateIndex(
                name: "ix_embedding_ivfflat",
                table: "embedding",
                column: "vector")
                .Annotation("Npgsql:IndexMethod", "ivfflat")
                .Annotation("Npgsql:IndexOperators", new[] { "vector_cosine_ops" })
                .Annotation("Npgsql:StorageParameter:lists", "100");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_embedding_ivfflat",
                table: "embedding");

            migrationBuilder.AlterColumn<Vector>(
                name: "vector",
                table: "embedding",
                type: "vector(4096)",
                maxLength: 4096,
                nullable: false,
                oldClrType: typeof(Vector),
                oldType: "vector(1024)",
                oldMaxLength: 1024);
        }
    }
}
