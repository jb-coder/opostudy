using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OpoStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGradingPreviousGrading : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "previous_grading_id",
                table: "gradings",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_gradings_previous_grading_id",
                table: "gradings",
                column: "previous_grading_id");

            migrationBuilder.CreateIndex(
                name: "ix_gradings_user_id_practical_case_id",
                table: "gradings",
                columns: new[] { "user_id", "practical_case_id" });

            migrationBuilder.AddForeignKey(
                name: "fk_gradings_gradings_previous_grading_id",
                table: "gradings",
                column: "previous_grading_id",
                principalTable: "gradings",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_gradings_gradings_previous_grading_id",
                table: "gradings");

            migrationBuilder.DropIndex(
                name: "ix_gradings_previous_grading_id",
                table: "gradings");

            migrationBuilder.DropIndex(
                name: "ix_gradings_user_id_practical_case_id",
                table: "gradings");

            migrationBuilder.DropColumn(
                name: "previous_grading_id",
                table: "gradings");
        }
    }
}
