using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClassMate_API.Migrations
{
    /// <inheritdoc />
    public partial class CorrectSheridanEmailDomain : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "InstitutionEmailDomains",
                keyColumn: "Id",
                keyValue: 2,
                column: "Domain",
                value: "shernet.sheridancollege.ca");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "InstitutionEmailDomains",
                keyColumn: "Id",
                keyValue: 2,
                column: "Domain",
                value: "sheridaninstitute.ca");
        }
    }
}
