using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ISKOTrack.Data.Migrations
{
    
    public partial class AddEnrollmentColumnsFix : Migration
    {
        
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF COL_LENGTH('StudentProfiles', 'EnrolledSchoolYear') IS NULL
                BEGIN
                    ALTER TABLE [StudentProfiles] ADD [EnrolledSchoolYear] nvarchar(20) NULL;
                END

                IF COL_LENGTH('StudentProfiles', 'EnrolledSemester') IS NULL
                BEGIN
                    ALTER TABLE [StudentProfiles] ADD [EnrolledSemester] nvarchar(20) NULL;
                END

                IF COL_LENGTH('StudentProfiles', 'EnrollmentStatus') IS NULL
                BEGIN
                    ALTER TABLE [StudentProfiles] ADD [EnrollmentStatus] nvarchar(20) NOT NULL DEFAULT 'Not Enrolled';
                END
            ");
        }

        
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EnrolledSchoolYear",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "EnrolledSemester",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "EnrollmentStatus",
                table: "StudentProfiles");
        }
    }
}
