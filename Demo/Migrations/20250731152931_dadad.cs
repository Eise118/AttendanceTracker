using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Demo.Migrations
{
    /// <inheritdoc />
    public partial class dadad : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // First, ensure we have at least one course record
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM Courses) 
                BEGIN
                    INSERT INTO Courses (Name, CourseCode) VALUES ('Default Course', 'DEF');
                END
            ");
            
            // Add the ClassroomPlace column first
            migrationBuilder.AddColumn<string>(
                name: "ClassroomPlace",
                table: "Classrooms",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "Default Location");
                
            // Add CourseId column with the ID of an existing course
            migrationBuilder.Sql(@"
                DECLARE @DefaultCourseId INT;
                SELECT TOP 1 @DefaultCourseId = Id FROM Courses ORDER BY Id;
                
                -- Add the CourseId column with the default value
                IF @DefaultCourseId IS NOT NULL
                BEGIN
                    EXEC('ALTER TABLE [Classrooms] ADD [CourseId] INT NOT NULL DEFAULT(' + @DefaultCourseId + ')');
                END
                ELSE
                BEGIN
                    -- Fallback if no courses exist (shouldn't happen due to the insert above)
                    ALTER TABLE [Classrooms] ADD [CourseId] INT NOT NULL DEFAULT(1);
                END
            ");
            
            // Now create the index and foreign key
            migrationBuilder.CreateIndex(
                name: "IX_Classrooms_CourseId",
                table: "Classrooms",
                column: "CourseId");

            migrationBuilder.AddForeignKey(
                name: "FK_Classrooms_Courses_CourseId",
                table: "Classrooms",
                column: "CourseId",
                principalTable: "Courses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Keep the Down method as-is
            migrationBuilder.DropForeignKey(
                name: "FK_Classrooms_Courses_CourseId",
                table: "Classrooms");

            migrationBuilder.DropIndex(
                name: "IX_Classrooms_CourseId",
                table: "Classrooms");

            migrationBuilder.DropColumn(
                name: "ClassroomPlace",
                table: "Classrooms");

            migrationBuilder.DropColumn(
                name: "CourseId",
                table: "Classrooms");
        }
    }
}
