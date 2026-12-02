using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PacaRent.Infra.Data;

#nullable disable

namespace PacaRent.Infra.Data.Migrations;

/// <summary>
/// Fase 2 — ADITIF SAJA. Tidak ada drop/rename/delete data. BELUM DIJALANKAN ke database mana pun.
/// Tabel baru: FavoriteTalents, UserBlocks, GalleryPhotos.
/// Kolom baru: PartnerProfiles.AvailabilityStatus/PausedUntil, Conversations (RequestStatus + mute/arsip/read), Reports.Category.
/// Percakapan lama otomatis RequestStatus=1 (Accepted) lewat default, jadi tidak ada chat yang terkunci.
/// Rollback: Down() membuang objek baru saja (data di objek baru hilang; data lama tidak tersentuh).
/// </summary>
[DbContext(typeof(PacaRentDbContext))]
[Migration("20261201000000_Phase2TrustAndDiscovery")]
public partial class Phase2TrustAndDiscovery : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>("AvailabilityStatus", "PartnerProfiles", "integer", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<DateTime>("PausedUntil", "PartnerProfiles", "timestamp with time zone", nullable: true);

        migrationBuilder.AddColumn<int>("RequestStatus", "Conversations", "integer", nullable: false, defaultValue: 1);
        migrationBuilder.AddColumn<bool>("MutedByUser", "Conversations", "boolean", nullable: false, defaultValue: false);
        migrationBuilder.AddColumn<bool>("MutedByPartner", "Conversations", "boolean", nullable: false, defaultValue: false);
        migrationBuilder.AddColumn<bool>("ArchivedByUser", "Conversations", "boolean", nullable: false, defaultValue: false);
        migrationBuilder.AddColumn<bool>("ArchivedByPartner", "Conversations", "boolean", nullable: false, defaultValue: false);
        migrationBuilder.AddColumn<DateTime>("UserReadAt", "Conversations", "timestamp with time zone", nullable: true);
        migrationBuilder.AddColumn<DateTime>("PartnerReadAt", "Conversations", "timestamp with time zone", nullable: true);

        migrationBuilder.AddColumn<string>("Category", "Reports", "text", nullable: false, defaultValue: "");

        migrationBuilder.CreateTable(
            name: "FavoriteTalents",
            columns: table => new
            {
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                PartnerId = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FavoriteTalents", x => new { x.UserId, x.PartnerId });
                table.ForeignKey("FK_FavoriteTalents_Users_UserId", x => x.UserId, "Users", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_FavoriteTalents_Users_PartnerId", x => x.PartnerId, "Users", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "UserBlocks",
            columns: table => new
            {
                BlockerId = table.Column<Guid>(type: "uuid", nullable: false),
                BlockedId = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserBlocks", x => new { x.BlockerId, x.BlockedId });
                table.ForeignKey("FK_UserBlocks_Users_BlockerId", x => x.BlockerId, "Users", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_UserBlocks_Users_BlockedId", x => x.BlockedId, "Users", "Id", onDelete: ReferentialAction.Cascade);
            });
        migrationBuilder.CreateIndex("IX_UserBlocks_BlockedId", "UserBlocks", "BlockedId");

        migrationBuilder.CreateTable(
            name: "GalleryPhotos",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PartnerId = table.Column<Guid>(type: "uuid", nullable: false),
                Data = table.Column<byte[]>(type: "bytea", nullable: false),
                ContentType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                SortOrder = table.Column<int>(type: "integer", nullable: false),
                IsPrimary = table.Column<bool>(type: "boolean", nullable: false),
                ModerationStatus = table.Column<int>(type: "integer", nullable: false),
                ModerationNote = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GalleryPhotos", x => x.Id);
                table.ForeignKey("FK_GalleryPhotos_Users_PartnerId", x => x.PartnerId, "Users", "Id", onDelete: ReferentialAction.Cascade);
            });
        migrationBuilder.CreateIndex("IX_GalleryPhotos_PartnerId_SortOrder", "GalleryPhotos", new[] { "PartnerId", "SortOrder" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("GalleryPhotos");
        migrationBuilder.DropTable("UserBlocks");
        migrationBuilder.DropTable("FavoriteTalents");
        migrationBuilder.DropColumn("Category", "Reports");
        foreach (var c in new[] { "PartnerReadAt", "UserReadAt", "ArchivedByPartner", "ArchivedByUser", "MutedByPartner", "MutedByUser", "RequestStatus" })
            migrationBuilder.DropColumn(c, "Conversations");
        migrationBuilder.DropColumn("PausedUntil", "PartnerProfiles");
        migrationBuilder.DropColumn("AvailabilityStatus", "PartnerProfiles");
    }
}
