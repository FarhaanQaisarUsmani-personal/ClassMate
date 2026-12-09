using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClassMate_API.Migrations
{
    /// <inheritdoc />
    public partial class AddDefaultCourseChat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsDefaultCourseChat",
                table: "Conversations",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql(
                @"UPDATE ""Conversations"" SET ""IsDefaultCourseChat"" = 1
                  WHERE ""Id"" IN (SELECT MIN(""Id"") FROM ""Conversations"" WHERE ""CourseId"" IS NOT NULL GROUP BY ""CourseId"");");

            migrationBuilder.CreateIndex(
                name: "IX_Conversations_CourseId",
                table: "Conversations",
                column: "CourseId",
                unique: true,
                filter: "\"IsDefaultCourseChat\" = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Conversations_CourseId",
                table: "Conversations");

            migrationBuilder.DropColumn(
                name: "IsDefaultCourseChat",
                table: "Conversations");
        }
    }
}
