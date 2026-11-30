using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OpoStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPracticalCaseTestFormat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "practical_case_id",
                table: "quiz_attempts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "topic_id",
                table: "questions",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "practical_case_id",
                table: "questions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "format",
                table: "practical_cases",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "ix_quiz_attempts_practical_case_id",
                table: "quiz_attempts",
                column: "practical_case_id");

            migrationBuilder.CreateIndex(
                name: "ix_questions_practical_case_id",
                table: "questions",
                column: "practical_case_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_questions_owner",
                table: "questions",
                sql: "(topic_id IS NULL) <> (practical_case_id IS NULL)");

            migrationBuilder.AddForeignKey(
                name: "fk_questions_practical_cases_practical_case_id",
                table: "questions",
                column: "practical_case_id",
                principalTable: "practical_cases",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_quiz_attempts_practical_cases_practical_case_id",
                table: "quiz_attempts",
                column: "practical_case_id",
                principalTable: "practical_cases",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_questions_practical_cases_practical_case_id",
                table: "questions");

            migrationBuilder.DropForeignKey(
                name: "fk_quiz_attempts_practical_cases_practical_case_id",
                table: "quiz_attempts");

            migrationBuilder.DropIndex(
                name: "ix_quiz_attempts_practical_case_id",
                table: "quiz_attempts");

            migrationBuilder.DropIndex(
                name: "ix_questions_practical_case_id",
                table: "questions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_questions_owner",
                table: "questions");

            migrationBuilder.DropColumn(
                name: "practical_case_id",
                table: "quiz_attempts");

            migrationBuilder.DropColumn(
                name: "practical_case_id",
                table: "questions");

            migrationBuilder.DropColumn(
                name: "format",
                table: "practical_cases");

            migrationBuilder.AlterColumn<Guid>(
                name: "topic_id",
                table: "questions",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
