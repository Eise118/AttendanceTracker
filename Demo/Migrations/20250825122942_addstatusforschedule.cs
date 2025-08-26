using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Demo.Migrations
{
    /// <inheritdoc />
    public partial class addstatusforschedule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ClassSessions_ClassSchedules_ClassScheduleId",
                table: "ClassSessions");

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "ClassSchedules",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddForeignKey(
                name: "FK_ClassSessions_ClassSchedules_ClassScheduleId",
                table: "ClassSessions",
                column: "ClassScheduleId",
                principalTable: "ClassSchedules",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ClassSessions_ClassSchedules_ClassScheduleId",
                table: "ClassSessions");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "ClassSchedules");

            migrationBuilder.AddForeignKey(
                name: "FK_ClassSessions_ClassSchedules_ClassScheduleId",
                table: "ClassSessions",
                column: "ClassScheduleId",
                principalTable: "ClassSchedules",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
