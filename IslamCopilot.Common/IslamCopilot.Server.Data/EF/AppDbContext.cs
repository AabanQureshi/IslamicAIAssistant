using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace IslamCopilot.Server.Data;
    public class AppDbContext : IdentityDbContext<ApplicationUser>
{
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        // Sample DbSet - replace with your actual entities
        public DbSet<Product> Products { get; set; }

        // V1 User Feature DbSets
        public DbSet<Bookmark> Bookmarks { get; set; }
        public DbSet<Favorite> Favorites { get; set; }
        public DbSet<ReadingProgress> ReadingProgresses { get; set; }
        public DbSet<ChatSession> ChatSessions { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }
        public DbSet<Feedback> Feedbacks { get; set; }
        public DbSet<ReferralCode> ReferralCodes { get; set; }
        public DbSet<ReferralRedemption> ReferralRedemptions { get; set; }
        public DbSet<Plan> Plans { get; set; }
        public DbSet<UserSubscription> UserSubscriptions { get; set; }
        public DbSet<CreditBalance> CreditBalances { get; set; }
        public DbSet<CreditTransaction> CreditTransactions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure your entities here
            modelBuilder.Entity<Product>(entity =>
            {
                entity.Property(e => e.Price).HasColumnType("decimal(18,2)");
            });

            // Bookmark configuration
            modelBuilder.Entity<Bookmark>(entity =>
            {
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => new { e.UserId, e.TargetType });
            });

            // Favorite configuration
            modelBuilder.Entity<Favorite>(entity =>
            {
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => new { e.UserId, e.TargetType });
            });

            // ReadingProgress configuration
            modelBuilder.Entity<ReadingProgress>(entity =>
            {
                entity.HasIndex(e => e.UserId);
                entity.Property(e => e.PercentComplete).HasColumnType("decimal(18,2)");
            });

            // ChatSession configuration
            modelBuilder.Entity<ChatSession>(entity =>
            {
                entity.HasIndex(e => e.UserId);
                entity.HasQueryFilter(e => !e.IsDeleted);
            });

            // ChatMessage configuration - FK to ChatSession with cascade delete
            modelBuilder.Entity<ChatMessage>(entity =>
            {
                entity.HasIndex(e => e.ChatSessionId);
                entity.HasOne(e => e.ChatSession)
                    .WithMany(e => e.Messages)
                    .HasForeignKey(e => e.ChatSessionId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Feedback configuration
            modelBuilder.Entity<Feedback>(entity =>
            {
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => new { e.TargetType, e.TargetId });
            });

            // ReferralCode configuration
            modelBuilder.Entity<ReferralCode>(entity =>
            {
                entity.HasIndex(e => e.Code).IsUnique();
                entity.HasIndex(e => e.OwnerId);
            });

            // ReferralRedemption configuration - FK to ReferralCode
            modelBuilder.Entity<ReferralRedemption>(entity =>
            {
                entity.HasIndex(e => e.ReferralCodeId);
                entity.HasIndex(e => e.UserId);
                entity.HasOne(e => e.ReferralCode)
                    .WithMany()
                    .HasForeignKey(e => e.ReferralCodeId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Plan configuration
            modelBuilder.Entity<Plan>(entity =>
            {
                entity.Property(e => e.Price).HasColumnType("decimal(18,2)");
            });

            // UserSubscription configuration - FK to Plan
            modelBuilder.Entity<UserSubscription>(entity =>
            {
                entity.HasIndex(e => e.UserId);
                entity.HasOne(e => e.Plan)
                    .WithMany()
                    .HasForeignKey(e => e.PlanId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasQueryFilter(e => !e.IsDeleted);
            });

            // CreditBalance configuration
            modelBuilder.Entity<CreditBalance>(entity =>
            {
                entity.HasIndex(e => e.UserId).IsUnique();
            });

            // CreditTransaction configuration
            modelBuilder.Entity<CreditTransaction>(entity =>
            {
                entity.HasIndex(e => e.UserId);
            });
        }
    }

