using Genesis_Core_Api.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Genesis_Core_Api.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261215000000_MakeAffiliateCompanyOptional")]
public partial class MakeAffiliateCompanyOptional : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<int>(
            name: "CompanyId", table: "Affiliates", type: "int", nullable: true,
            oldClrType: typeof(int), oldType: "int");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF EXISTS (SELECT 1 FROM Affiliates WHERE CompanyId IS NULL)
                THROW 50001, 'Affiliates without a company prevent this rollback.', 1;
            """);
        migrationBuilder.AlterColumn<int>(
            name: "CompanyId", table: "Affiliates", type: "int", nullable: false,
            oldClrType: typeof(int), oldType: "int", oldNullable: true);
    }
}
