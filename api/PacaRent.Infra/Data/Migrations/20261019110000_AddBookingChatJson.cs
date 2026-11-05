using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PacaRent.Infra.Data;

#nullable disable

namespace PacaRent.Infra.Data.Migrations;

// Attributes were missing, so EF never discovered/applied this migration on Postgres.
// Up() is idempotent (IF NOT EXISTS) in case the schema was patched by hand meanwhile.
[DbContext(typeof(PacaRentDbContext))]
[Migration("20261019110000_AddBookingChatJson")]
public partial class AddBookingChatJson : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE "Bookings" ADD COLUMN IF NOT EXISTS "ChatJson" jsonb NOT NULL DEFAULT '[]';
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "ChatJson", table: "Bookings");
    }
}
