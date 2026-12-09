using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace EduGate.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchools : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Schools",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Location = table.Column<Point>(type: "geography", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Schools", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SchoolGrades",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SchoolId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GradeLevel = table.Column<int>(type: "int", nullable: false),
                    Capacity = table.Column<int>(type: "int", nullable: false),
                    AcceptedCount = table.Column<int>(type: "int", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolGrades", x => x.Id);
                    table.CheckConstraint("CK_SchoolGrades_AcceptedCount", "[AcceptedCount] >= 0 AND [AcceptedCount] <= [Capacity]");
                    table.CheckConstraint("CK_SchoolGrades_Capacity", "[Capacity] > 0");
                    table.CheckConstraint("CK_SchoolGrades_GradeLevel", "[GradeLevel] BETWEEN 0 AND 12");
                    table.ForeignKey(
                        name: "FK_SchoolGrades_Schools_SchoolId",
                        column: x => x.SchoolId,
                        principalTable: "Schools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SchoolGrades_SchoolId_GradeLevel",
                table: "SchoolGrades",
                columns: new[] { "SchoolId", "GradeLevel" },
                unique: true);

            migrationBuilder.Sql(
                "CREATE SPATIAL INDEX SIX_Schools_Location ON Schools(Location) USING GEOGRAPHY_AUTO_GRID;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX SIX_Schools_Location ON Schools;");
            migrationBuilder.DropTable(
                name: "SchoolGrades");

            migrationBuilder.DropTable(
                name: "Schools");
        }
    }
}
