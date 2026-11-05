using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PacaRent.Infra.Data;

#nullable disable

namespace PacaRent.Infra.Data.Migrations;

// Attributes were missing, so EF never discovered/applied this migration on Postgres.
// Up() is idempotent (IF NOT EXISTS) in case the schema was patched by hand meanwhile.
[DbContext(typeof(PacaRentDbContext))]
[Migration("20261020173000_AddPartnerServices")]
public partial class AddPartnerServices : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE "PartnerProfiles" ADD COLUMN IF NOT EXISTS "ServicesJson" jsonb NOT NULL DEFAULT '[]';
            ALTER TABLE "PartnerProfiles" ADD COLUMN IF NOT EXISTS "ServiceDescription" character varying(1000) NOT NULL DEFAULT '';
            INSERT INTO "Categories" ("Name", "IsActive")
            SELECT 'Lainnya', TRUE
            WHERE NOT EXISTS (SELECT 1 FROM "Categories" WHERE LOWER("Name") = 'lainnya');
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DELETE FROM \"Categories\" WHERE LOWER(\"Name\") = 'lainnya';");
        migrationBuilder.DropColumn(name: "ServicesJson", table: "PartnerProfiles");
        migrationBuilder.DropColumn(name: "ServiceDescription", table: "PartnerProfiles");
    }
}
