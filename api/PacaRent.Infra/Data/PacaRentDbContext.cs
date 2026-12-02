using Microsoft.EntityFrameworkCore;
using PacaRent.Core.Entities;

namespace PacaRent.Infra.Data;

public class PacaRentDbContext(DbContextOptions<PacaRentDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<PartnerProfile> PartnerProfiles => Set<PartnerProfile>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<PartnerCategory> PartnerCategories => Set<PartnerCategory>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<OtpChallenge> OtpChallenges => Set<OtpChallenge>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<BoostActivation> BoostActivations => Set<BoostActivation>();
    public DbSet<ProfileView> ProfileViews => Set<ProfileView>();
    public DbSet<FavoriteTalent> FavoriteTalents => Set<FavoriteTalent>();
    public DbSet<UserBlock> UserBlocks => Set<UserBlock>();
    public DbSet<GalleryPhoto> GalleryPhotos => Set<GalleryPhoto>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Email).IsUnique().HasFilter("\"Email\" IS NOT NULL");
            e.HasIndex(x => x.Phone).IsUnique().HasFilter("\"Phone\" IS NOT NULL");
        });

        modelBuilder.Entity<UserProfile>(e =>
        {
            e.HasKey(x => x.UserId);
            e.HasOne(x => x.User).WithOne(x => x.Profile).HasForeignKey<UserProfile>(x => x.UserId);
        });

        modelBuilder.Entity<PartnerProfile>(e =>
        {
            e.HasKey(x => x.UserId);
            e.HasOne(x => x.User).WithOne(x => x.PartnerProfile).HasForeignKey<PartnerProfile>(x => x.UserId);
            e.Property(x => x.ServicesJson).HasColumnType("jsonb").HasDefaultValue("[]");
            e.Property(x => x.ServiceDescription).HasMaxLength(1000);
            e.Property(x => x.HourlyRate).HasPrecision(18, 2);
        });

        modelBuilder.Entity<PartnerCategory>(e =>
        {
            e.HasKey(x => new { x.PartnerId, x.CategoryId });
        });

        modelBuilder.Entity<Booking>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
            e.Property(x => x.ChatJson).HasColumnType("jsonb").HasDefaultValue("[]");
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Partner).WithMany().HasForeignKey(x => x.PartnerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Conversation>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.MessagesJson).HasColumnType("jsonb").HasDefaultValue("[]");
            e.HasIndex(x => new { x.UserId, x.PartnerId }).IsUnique();
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Partner).WithMany().HasForeignKey(x => x.PartnerId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Message>(e =>
        {
            e.HasKey(x => x.Id);
            e.ToTable(t => t.HasCheckConstraint("CK_Messages_ExactlyOneParent", "(\"BookingId\" IS NULL) <> (\"ConversationId\" IS NULL)"));
            e.Property(x => x.Text).HasMaxLength(2000);
            e.HasOne(x => x.Booking).WithMany().HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Conversation).WithMany().HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Sender).WithMany().HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.BookingId, x.SentAt });
            e.HasIndex(x => new { x.ConversationId, x.SentAt });
            e.HasIndex(x => x.SenderId);
        });

        modelBuilder.Entity<OtpChallenge>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.Destination, x.CreatedAt });
        });

        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.HasIndex(x => x.TokenHash).IsUnique();
        });

        modelBuilder.Entity<Payment>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.BookingId).IsUnique();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.PlatformFee).HasPrecision(18, 2);
        });

        modelBuilder.Entity<Review>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.BookingId, x.ReviewerId }).IsUnique();
        });

        modelBuilder.Entity<Subscription>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.UserId, x.Status });
        });

        modelBuilder.Entity<BoostActivation>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Partner).WithMany().HasForeignKey(x => x.PartnerId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.PartnerId, x.ExpiresAt });
        });

        modelBuilder.Entity<FavoriteTalent>(e =>
        {
            e.HasKey(x => new { x.UserId, x.PartnerId });
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Partner).WithMany().HasForeignKey(x => x.PartnerId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserBlock>(e =>
        {
            e.HasKey(x => new { x.BlockerId, x.BlockedId });
            e.HasIndex(x => x.BlockedId);
            e.HasOne(x => x.Blocker).WithMany().HasForeignKey(x => x.BlockerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Blocked).WithMany().HasForeignKey(x => x.BlockedId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GalleryPhoto>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.PartnerId, x.SortOrder });
            e.Property(x => x.Data).HasColumnType("bytea");
            e.Property(x => x.ContentType).HasMaxLength(50);
            e.HasOne(x => x.Partner).WithMany().HasForeignKey(x => x.PartnerId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ProfileView>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Partner).WithMany().HasForeignKey(x => x.PartnerId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.PartnerId);
        });
    }
}
