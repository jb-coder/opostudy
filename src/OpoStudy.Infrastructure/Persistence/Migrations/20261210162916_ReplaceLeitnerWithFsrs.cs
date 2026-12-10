using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OpoStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceLeitnerWithFsrs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "desired_retention_percent",
                table: "users",
                type: "integer",
                nullable: false,
                defaultValue: 90);

            migrationBuilder.AddColumn<double>(
                name: "stability",
                table: "review_schedules",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "difficulty",
                table: "review_schedules",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "last_reviewed_on",
                table: "review_schedules",
                type: "date",
                nullable: true);

            // Fill from the Leitner box. Literal values on purpose: the migration must not depend on the FSRS parameters in code.
            // - stability: the interval of the box (2^box days); with retention 0.9 FSRS gives an interval equal to the stability.
            // - difficulty: the FSRS-6 initial difficulty (py-fsrs 6.3.4 defaults) of Again (6.4133) for box 0 and of Good (2.1181) otherwise.
            // - last_reviewed_on: due_on - 2^box days, so due_on - last_reviewed_on is exactly the stability.
            migrationBuilder.Sql(
                """
                UPDATE review_schedules
                SET stability = power(2, box),
                    difficulty = CASE WHEN box = 0 THEN 6.4133 ELSE 2.1181 END,
                    last_reviewed_on = due_on - power(2, box)::int;
                """);

            migrationBuilder.AlterColumn<double>(
                name: "stability",
                table: "review_schedules",
                type: "double precision",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "double precision",
                oldNullable: true);

            migrationBuilder.AlterColumn<double>(
                name: "difficulty",
                table: "review_schedules",
                type: "double precision",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "double precision",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateOnly>(
                name: "last_reviewed_on",
                table: "review_schedules",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "box",
                table: "review_schedules");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "box",
                table: "review_schedules",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(
                "UPDATE review_schedules SET box = least(6, greatest(0, round(log(2, stability::numeric))));");

            migrationBuilder.DropColumn(
                name: "desired_retention_percent",
                table: "users");

            migrationBuilder.DropColumn(
                name: "difficulty",
                table: "review_schedules");

            migrationBuilder.DropColumn(
                name: "last_reviewed_on",
                table: "review_schedules");

            migrationBuilder.DropColumn(
                name: "stability",
                table: "review_schedules");
        }
    }
}
