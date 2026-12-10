using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OpoStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOfficialExams : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_questions_owner",
                table: "questions");

            migrationBuilder.AddColumn<TimeSpan>(
                name: "official_exam_duration",
                table: "quiz_attempts",
                type: "interval",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "official_exam_id",
                table: "quiz_attempts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "official_exam_passed",
                table: "quiz_attempts",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "official_exam_id",
                table: "questions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "official_exams",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    exam_id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    organization = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    call_reference = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    held_on = table.Column<DateOnly>(type: "date", nullable: false),
                    duration_minutes = table.Column<int>(type: "integer", nullable: false),
                    pass_score = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    cases = table.Column<string>(type: "jsonb", nullable: true),
                    parts = table.Column<string>(type: "jsonb", nullable: true),
                    sources = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_official_exams", x => x.id);
                    table.ForeignKey(
                        name: "fk_official_exams_exams_exam_id",
                        column: x => x.exam_id,
                        principalTable: "exams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "official_exam_questions",
                columns: table => new
                {
                    official_exam_id = table.Column<Guid>(type: "uuid", nullable: false),
                    question_id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<int>(type: "integer", nullable: false),
                    part_number = table.Column<int>(type: "integer", nullable: false),
                    is_reserve = table.Column<bool>(type: "boolean", nullable: false),
                    is_annulled = table.Column<bool>(type: "boolean", nullable: false),
                    case_code = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true),
                    outdated_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_official_exam_questions", x => new { x.official_exam_id, x.question_id });
                    table.ForeignKey(
                        name: "fk_official_exam_questions_official_exams_official_exam_id",
                        column: x => x.official_exam_id,
                        principalTable: "official_exams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_official_exam_questions_questions_question_id",
                        column: x => x.question_id,
                        principalTable: "questions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_quiz_attempts_official_exam_id",
                table: "quiz_attempts",
                column: "official_exam_id");

            migrationBuilder.CreateIndex(
                name: "ix_questions_official_exam_id",
                table: "questions",
                column: "official_exam_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_questions_owner",
                table: "questions",
                sql: "num_nonnulls(topic_id, practical_case_id, official_exam_id) = 1");

            migrationBuilder.CreateIndex(
                name: "ix_official_exam_questions_official_exam_id_number",
                table: "official_exam_questions",
                columns: new[] { "official_exam_id", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_official_exam_questions_question_id",
                table: "official_exam_questions",
                column: "question_id");

            migrationBuilder.CreateIndex(
                name: "ix_official_exams_exam_id_slug",
                table: "official_exams",
                columns: new[] { "exam_id", "slug" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_questions_official_exams_official_exam_id",
                table: "questions",
                column: "official_exam_id",
                principalTable: "official_exams",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_quiz_attempts_official_exams_official_exam_id",
                table: "quiz_attempts",
                column: "official_exam_id",
                principalTable: "official_exams",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_questions_official_exams_official_exam_id",
                table: "questions");

            migrationBuilder.DropForeignKey(
                name: "fk_quiz_attempts_official_exams_official_exam_id",
                table: "quiz_attempts");

            migrationBuilder.DropTable(
                name: "official_exam_questions");

            migrationBuilder.DropTable(
                name: "official_exams");

            migrationBuilder.DropIndex(
                name: "ix_quiz_attempts_official_exam_id",
                table: "quiz_attempts");

            migrationBuilder.DropIndex(
                name: "ix_questions_official_exam_id",
                table: "questions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_questions_owner",
                table: "questions");

            migrationBuilder.DropColumn(
                name: "official_exam_duration",
                table: "quiz_attempts");

            migrationBuilder.DropColumn(
                name: "official_exam_id",
                table: "quiz_attempts");

            migrationBuilder.DropColumn(
                name: "official_exam_passed",
                table: "quiz_attempts");

            migrationBuilder.DropColumn(
                name: "official_exam_id",
                table: "questions");

            migrationBuilder.AddCheckConstraint(
                name: "ck_questions_owner",
                table: "questions",
                sql: "(topic_id IS NULL) <> (practical_case_id IS NULL)");
        }
    }
}
