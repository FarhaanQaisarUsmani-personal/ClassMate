using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClassMate_API.Migrations
{
    /// <inheritdoc />
    public partial class EnforceNormalizedDomains : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Domain_Format",
                table: "InstitutionEmailDomains");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Domain_Format",
                table: "InstitutionEmailDomains",
                sql: "Domain COLLATE BINARY = lower(trim(Domain)) AND instr(Domain, '.') > 1 AND instr(Domain, '@') = 0 AND instr(Domain, ' ') = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Domain_Format",
                table: "InstitutionEmailDomains");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Domain_Format",
                table: "InstitutionEmailDomains",
                sql: "Domain = lower(trim(Domain)) AND instr(Domain, '.') > 1 AND instr(Domain, '@') = 0 AND instr(Domain, ' ') = 0");
        }
    }
}
