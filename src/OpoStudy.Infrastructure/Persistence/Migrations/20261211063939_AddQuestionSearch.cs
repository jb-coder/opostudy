using Microsoft.EntityFrameworkCore.Migrations;
using NpgsqlTypes;

#nullable disable

namespace OpoStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionSearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:unaccent", ",,");

            // The text search configuration must exist before the generated columns that use it.
            migrationBuilder.Sql(
                """
                CREATE TEXT SEARCH CONFIGURATION es_unaccent (COPY = spanish);
                ALTER TEXT SEARCH CONFIGURATION es_unaccent
                    ALTER MAPPING FOR hword, hword_part, word WITH unaccent, spanish_stem;
                """);

            migrationBuilder.AddColumn<NpgsqlTsVector>(
                name: "search_vector",
                table: "questions",
                type: "tsvector",
                nullable: true,
                computedColumnSql: "setweight(to_tsvector('es_unaccent', statement), 'A') || setweight(to_tsvector('es_unaccent', coalesce(explanation, '')), 'C')",
                stored: true);

            migrationBuilder.AddColumn<NpgsqlTsVector>(
                name: "search_vector",
                table: "answer_options",
                type: "tsvector",
                nullable: true,
                computedColumnSql: "to_tsvector('es_unaccent', text)",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "ix_questions_search_vector",
                table: "questions",
                column: "search_vector")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "ix_answer_options_search_vector",
                table: "answer_options",
                column: "search_vector")
                .Annotation("Npgsql:IndexMethod", "gin");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_questions_search_vector",
                table: "questions");

            migrationBuilder.DropIndex(
                name: "ix_answer_options_search_vector",
                table: "answer_options");

            migrationBuilder.DropColumn(
                name: "search_vector",
                table: "questions");

            migrationBuilder.DropColumn(
                name: "search_vector",
                table: "answer_options");

            // The unaccent extension is kept: it may be used by other objects.
            migrationBuilder.Sql("DROP TEXT SEARCH CONFIGURATION IF EXISTS es_unaccent;");
        }
    }
}
