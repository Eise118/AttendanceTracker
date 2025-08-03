using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Demo.Migrations
{
    /// <inheritdoc />
    public partial class adaddadc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ClassroomStudent_Classrooms_ClassroomId",
                table: "ClassroomStudent");

            migrationBuilder.DropForeignKey(
                name: "FK_ClassroomStudent_Users_StudentId",
                table: "ClassroomStudent");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ClassroomStudent",
                table: "ClassroomStudent");

            migrationBuilder.RenameTable(
                name: "ClassroomStudent",
                newName: "ClassroomStudents");

            migrationBuilder.RenameIndex(
                name: "IX_ClassroomStudent_StudentId",
                table: "ClassroomStudents",
                newName: "IX_ClassroomStudents_StudentId");

            migrationBuilder.RenameIndex(
                name: "IX_ClassroomStudent_ClassroomId",
                table: "ClassroomStudents",
                newName: "IX_ClassroomStudents_ClassroomId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ClassroomStudents",
                table: "ClassroomStudents",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ClassroomStudents_Classrooms_ClassroomId",
                table: "ClassroomStudents",
                column: "ClassroomId",
                principalTable: "Classrooms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ClassroomStudents_Users_StudentId",
                table: "ClassroomStudents",
                column: "StudentId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ClassroomStudents_Classrooms_ClassroomId",
                table: "ClassroomStudents");

            migrationBuilder.DropForeignKey(
                name: "FK_ClassroomStudents_Users_StudentId",
                table: "ClassroomStudents");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ClassroomStudents",
                table: "ClassroomStudents");

            migrationBuilder.RenameTable(
                name: "ClassroomStudents",
                newName: "ClassroomStudent");

            migrationBuilder.RenameIndex(
                name: "IX_ClassroomStudents_StudentId",
                table: "ClassroomStudent",
                newName: "IX_ClassroomStudent_StudentId");

            migrationBuilder.RenameIndex(
                name: "IX_ClassroomStudents_ClassroomId",
                table: "ClassroomStudent",
                newName: "IX_ClassroomStudent_ClassroomId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ClassroomStudent",
                table: "ClassroomStudent",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ClassroomStudent_Classrooms_ClassroomId",
                table: "ClassroomStudent",
                column: "ClassroomId",
                principalTable: "Classrooms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ClassroomStudent_Users_StudentId",
                table: "ClassroomStudent",
                column: "StudentId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
