using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ISKOTrack.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEligibilityCriteria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EligibilityCriteria",
                columns: table => new
                {
                    EligibilityCriteriaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ScholarshipId = table.Column<int>(type: "int", nullable: false),
                    Field = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Operator = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    RequiredValue = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsStrict = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EligibilityCriteria", x => x.EligibilityCriteriaId);
                    table.ForeignKey(
                        name: "FK_EligibilityCriteria_Scholarships_ScholarshipId",
                        column: x => x.ScholarshipId,
                        principalTable: "Scholarships",
                        principalColumn: "ScholarshipId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EligibilityCriteria_ScholarshipId",
                table: "EligibilityCriteria",
                column: "ScholarshipId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EligibilityCriteria");
        }
    }
}
