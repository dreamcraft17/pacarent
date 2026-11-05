using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PacaRent.Infra.Data;

#nullable disable

namespace PacaRent.Infra.Data.Migrations;

/// <summary>
/// 1. Chat moves from a JSON blob per row (Bookings.ChatJson / Conversations.MessagesJson —
///    read-modify-write, concurrent sends overwrite each other) to an append-only Messages table.
///    Existing messages are backfilled; the old JSON columns are kept for rollback.
/// 2. Users.ContactVerifiedAt — existing users are treated as verified so nobody gets locked out.
/// 3. OtpChallenges.FailedAttempts — brute-force cap per challenge.
/// 4. Unique index on RefreshTokens.TokenHash (lookup by hash on every refresh).
/// </summary>
[DbContext(typeof(PacaRentDbContext))]
[Migration("20261105000000_MessagesTableAndAuthHardening")]
public partial class MessagesTableAndAuthHardening : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Messages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                BookingId = table.Column<Guid>(type: "uuid", nullable: true),
                ConversationId = table.Column<Guid>(type: "uuid", nullable: true),
                SenderId = table.Column<Guid>(type: "uuid", nullable: false),
                Text = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                SentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Messages", x => x.Id);
                table.ForeignKey("FK_Messages_Bookings_BookingId", x => x.BookingId, "Bookings", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_Messages_Conversations_ConversationId", x => x.ConversationId, "Conversations", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_Messages_Users_SenderId", x => x.SenderId, "Users", "Id", onDelete: ReferentialAction.Restrict);
                table.CheckConstraint("CK_Messages_ExactlyOneParent", "(\"BookingId\" IS NULL) <> (\"ConversationId\" IS NULL)");
            });

        migrationBuilder.CreateIndex(name: "IX_Messages_BookingId_SentAt", table: "Messages", columns: new[] { "BookingId", "SentAt" });
        migrationBuilder.CreateIndex(name: "IX_Messages_ConversationId_SentAt", table: "Messages", columns: new[] { "ConversationId", "SentAt" });
        migrationBuilder.CreateIndex(name: "IX_Messages_SenderId", table: "Messages", column: "SenderId");

        // Backfill. JSON keys are camelCase (JsonSerializerDefaults.Web). Skip malformed entries
        // and senders that no longer exist so the FK can't fail the migration.
        migrationBuilder.Sql("""
            INSERT INTO "Messages" ("Id", "BookingId", "ConversationId", "SenderId", "Text", "SentAt")
            SELECT (m->>'id')::uuid, b."Id", NULL, (m->>'senderId')::uuid, LEFT(m->>'text', 2000), (m->>'sentAt')::timestamptz
            FROM "Bookings" b
            CROSS JOIN LATERAL jsonb_array_elements(CASE WHEN jsonb_typeof(b."ChatJson") = 'array' THEN b."ChatJson" ELSE '[]'::jsonb END) m
            WHERE m ? 'id' AND m ? 'senderId' AND m ? 'text' AND m ? 'sentAt'
              AND EXISTS (SELECT 1 FROM "Users" u WHERE u."Id" = (m->>'senderId')::uuid)
            ON CONFLICT ("Id") DO NOTHING;

            INSERT INTO "Messages" ("Id", "BookingId", "ConversationId", "SenderId", "Text", "SentAt")
            SELECT (m->>'id')::uuid, NULL, c."Id", (m->>'senderId')::uuid, LEFT(m->>'text', 2000), (m->>'sentAt')::timestamptz
            FROM "Conversations" c
            CROSS JOIN LATERAL jsonb_array_elements(CASE WHEN jsonb_typeof(c."MessagesJson") = 'array' THEN c."MessagesJson" ELSE '[]'::jsonb END) m
            WHERE m ? 'id' AND m ? 'senderId' AND m ? 'text' AND m ? 'sentAt'
              AND EXISTS (SELECT 1 FROM "Users" u WHERE u."Id" = (m->>'senderId')::uuid)
            ON CONFLICT ("Id") DO NOTHING;
            """);

        migrationBuilder.AddColumn<DateTime>(
            name: "ContactVerifiedAt",
            table: "Users",
            type: "timestamp with time zone",
            nullable: true);
        migrationBuilder.Sql("""UPDATE "Users" SET "ContactVerifiedAt" = NOW() WHERE "ContactVerifiedAt" IS NULL;""");

        migrationBuilder.AddColumn<int>(
            name: "FailedAttempts",
            table: "OtpChallenges",
            type: "integer",
            nullable: false,
            defaultValue: 0);
        migrationBuilder.CreateIndex(name: "IX_OtpChallenges_Destination_CreatedAt", table: "OtpChallenges", columns: new[] { "Destination", "CreatedAt" });

        migrationBuilder.CreateIndex(name: "IX_RefreshTokens_TokenHash", table: "RefreshTokens", column: "TokenHash", unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_RefreshTokens_TokenHash", table: "RefreshTokens");
        migrationBuilder.DropIndex(name: "IX_OtpChallenges_Destination_CreatedAt", table: "OtpChallenges");
        migrationBuilder.DropColumn(name: "FailedAttempts", table: "OtpChallenges");
        migrationBuilder.DropColumn(name: "ContactVerifiedAt", table: "Users");
        migrationBuilder.DropTable(name: "Messages");
    }
}
