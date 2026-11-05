using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PacaRent.Infra.Data;

#nullable disable

namespace PacaRent.Infra.Data.Migrations;

// Attributes were missing, so EF never discovered/applied this migration on Postgres.
// Up() is idempotent (IF NOT EXISTS) in case the schema was patched by hand meanwhile.
[DbContext(typeof(PacaRentDbContext))]
[Migration("20261020170000_AddConversations")]
public partial class AddConversations : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE IF NOT EXISTS "Conversations" (
                "Id" uuid NOT NULL,
                "UserId" uuid NOT NULL,
                "PartnerId" uuid NOT NULL,
                "MessagesJson" jsonb NOT NULL DEFAULT '[]',
                "CreatedAt" timestamp with time zone NOT NULL,
                "UpdatedAt" timestamp with time zone NOT NULL,
                CONSTRAINT "PK_Conversations" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_Conversations_Users_PartnerId" FOREIGN KEY ("PartnerId") REFERENCES "Users" ("Id") ON DELETE CASCADE,
                CONSTRAINT "FK_Conversations_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
            );
            CREATE INDEX IF NOT EXISTS "IX_Conversations_PartnerId" ON "Conversations" ("PartnerId");
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_Conversations_UserId_PartnerId" ON "Conversations" ("UserId", "PartnerId");
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable(name: "Conversations");
}
