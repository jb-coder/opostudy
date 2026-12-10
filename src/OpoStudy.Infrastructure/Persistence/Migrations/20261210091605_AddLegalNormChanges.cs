using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OpoStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLegalNormChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "source_changed_on",
                table: "questions",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "source_verified_on",
                table: "questions",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "legal_norms",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    checked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_legal_norms", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "legal_norm_blocks",
                columns: table => new
                {
                    norm_id = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    block_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    updated_on = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_legal_norm_blocks", x => new { x.norm_id, x.block_id });
                    table.ForeignKey(
                        name: "fk_legal_norm_blocks_legal_norms_norm_id",
                        column: x => x.norm_id,
                        principalTable: "legal_norms",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_questions_source_changed_on",
                table: "questions",
                column: "source_changed_on",
                filter: "source_changed_on IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "legal_norm_blocks");

            migrationBuilder.DropTable(
                name: "legal_norms");

            migrationBuilder.DropIndex(
                name: "ix_questions_source_changed_on",
                table: "questions");

            migrationBuilder.DropColumn(
                name: "source_changed_on",
                table: "questions");

            migrationBuilder.DropColumn(
                name: "source_verified_on",
                table: "questions");
        }
    }
}
