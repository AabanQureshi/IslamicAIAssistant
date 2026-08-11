using System;
using System.Collections.Generic;
using IslamCopilot.Server.Data.EF;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace IslamCopilot.Server.Data.Data;

public partial class IslamCopilotDbContext : IdentityDbContext<ApplicationUser>
{
    public IslamCopilotDbContext()
    {
    }

    public IslamCopilotDbContext(DbContextOptions<IslamCopilotDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Ayah> Ayahs { get; set; }

    public virtual DbSet<Embedding> Embeddings { get; set; }

    public virtual DbSet<Hadith> Hadiths { get; set; }

    public virtual DbSet<Hadithbook> Hadithbooks { get; set; }

    public virtual DbSet<Hadithchapter> Hadithchapters { get; set; }

    public virtual DbSet<Quranmetadatum> Quranmetadata { get; set; }

    public virtual DbSet<Surah> Surahs { get; set; }

    public virtual DbSet<Tafsir> Tafsirs { get; set; }

    public virtual DbSet<Translation> Translations { get; set; }

    // ── App features ──
    public virtual DbSet<ChatSession> ChatSessions { get; set; }
    public virtual DbSet<ChatMessage> ChatMessages { get; set; }
    public virtual DbSet<SessionContextCache> SessionContextCaches { get; set; }
    public virtual DbSet<Bookmark> Bookmarks { get; set; }
    public virtual DbSet<Favorite> Favorites { get; set; }
    public virtual DbSet<ReadingProgress> ReadingProgress { get; set; }
    public virtual DbSet<Feedback> Feedback { get; set; }
    public virtual DbSet<Plan> Plans { get; set; }
    public virtual DbSet<Subscription> Subscriptions { get; set; }
    public virtual DbSet<CreditTransaction> CreditTransactions { get; set; }
    public virtual DbSet<ReferralCode> ReferralCodes { get; set; }
    public virtual DbSet<ReferralRedemption> ReferralRedemptions { get; set; }
    public virtual DbSet<AuditLog> AuditLogs { get; set; }
    public virtual DbSet<RefreshToken> RefreshTokens { get; set; }
    public virtual DbSet<PromoCampaign> PromoCampaigns { get; set; }
    public virtual DbSet<PromoRedemption> PromoRedemptions { get; set; }
    public virtual DbSet<UserPreferences> UserPreferences { get; set; }
    public virtual DbSet<SitePage> SitePages { get; set; }
    public virtual DbSet<PageSection> PageSections { get; set; }
    public virtual DbSet<PageSectionLocalization> PageSectionLocalizations { get; set; }
    public virtual DbSet<PageSeo> PageSeos { get; set; }
    public virtual DbSet<RolePermission> RolePermissions { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder); // configures Identity types (AspNetUsers, keyless passkey data, etc.)

        modelBuilder.HasPostgresExtension("vector");

        modelBuilder.Entity<Ayah>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("ayah_pkey");

            entity.ToTable("ayah");

            entity.HasIndex(e => new { e.Surahid, e.Ayahnumber }, "ayah_surahid_ayahnumber_key").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Ayahnumber).HasColumnName("ayahnumber");
            entity.Property(e => e.Hizbquarter).HasColumnName("hizbquarter");
            entity.Property(e => e.Juznumber).HasColumnName("juznumber");
            entity.Property(e => e.Manzil).HasColumnName("manzil");
            entity.Property(e => e.Rukunumber).HasColumnName("rukunumber");
            entity.Property(e => e.Sajda).HasColumnName("sajda");
            entity.Property(e => e.Sajdatype)
                .HasMaxLength(50)
                .HasColumnName("sajdatype");
            entity.Property(e => e.Surahid).HasColumnName("surahid");
            entity.Property(e => e.Textarabic).HasColumnName("textarabic");

            entity.HasOne(d => d.Surah).WithMany(p => p.Ayahs)
                .HasForeignKey(d => d.Surahid)
                .HasConstraintName("ayah_surahid_fkey");
        });

        modelBuilder.Entity<Embedding>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("embedding_pkey");

            entity.ToTable("embedding");

            entity.HasIndex(e => new { e.Sourcetype, e.Sourceid }, "ix_embedding_source");

            // IVFFlat on the vector column. HNSW was tried but the 64MB-shm container cannot
            // build HNSW's graph over 84k vectors ("graph no longer fits into
            // maintenance_work_mem"), producing a degenerate index that silently dropped
            // results. IVFFlat builds in bounded memory and returns the correct top-K.
            entity.HasIndex(e => e.Vector, "ix_embedding_ivfflat")
                .HasMethod("ivfflat")
                .HasOperators("vector_cosine_ops")
                .HasAnnotation("Npgsql:StorageParameter:lists", "100");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Content).HasColumnName("content");
            entity.Property(e => e.Createdat)
                .HasDefaultValueSql("now()")
                .HasColumnName("createdat");
            entity.Property(e => e.Model)
                .HasMaxLength(100)
                .HasColumnName("model");
            entity.Property(e => e.Sourceid).HasColumnName("sourceid");
            entity.Property(e => e.Sourcetype)
                .HasMaxLength(30)
                .HasColumnName("sourcetype");
            entity.Property(e => e.Vector)
                .HasMaxLength(1024)
                .HasColumnName("vector");
        });

        modelBuilder.Entity<Hadith>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("hadith_pkey");

            entity.ToTable("hadith");

            entity.HasIndex(e => new { e.Bookid, e.Chapterid, e.Hadithnumber }, "ux_hadith_book_chapter_number").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Bookid).HasColumnName("bookid");
            entity.Property(e => e.Chapterid).HasColumnName("chapterid");
            entity.Property(e => e.Grade)
                .HasMaxLength(100)
                .HasColumnName("grade");
            entity.Property(e => e.Hadithnumber)
                .HasMaxLength(100)
                .HasColumnName("hadithnumber");
            entity.Property(e => e.Narratorarabic).HasColumnName("narratorarabic");
            entity.Property(e => e.Narratorenglish).HasColumnName("narratorenglish");
            entity.Property(e => e.Narratorurdu).HasColumnName("narratorurdu");
            entity.Property(e => e.Textarabic).HasColumnName("textarabic");
            entity.Property(e => e.Textenglish).HasColumnName("textenglish");
            entity.Property(e => e.Texturdu).HasColumnName("texturdu");
            entity.Property(e => e.Volume)
                .HasMaxLength(50)
                .HasColumnName("volume");

            entity.HasOne(d => d.Book).WithMany(p => p.Hadiths)
                .HasForeignKey(d => d.Bookid)
                .HasConstraintName("hadith_bookid_fkey");

            entity.HasOne(d => d.Chapter).WithMany(p => p.Hadiths)
                .HasForeignKey(d => d.Chapterid)
                .HasConstraintName("hadith_chapterid_fkey");
        });

        modelBuilder.Entity<Hadithbook>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("hadithbook_pkey");

            entity.ToTable("hadithbook");

            entity.HasIndex(e => e.Slug, "hadithbook_slug_key").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Bookname)
                .HasMaxLength(150)
                .HasColumnName("bookname");
            entity.Property(e => e.Chapterscount).HasColumnName("chapterscount");
            entity.Property(e => e.Hadithscount).HasColumnName("hadithscount");
            entity.Property(e => e.Slug)
                .HasMaxLength(100)
                .HasColumnName("slug");
            entity.Property(e => e.Writerdeath)
                .HasMaxLength(100)
                .HasColumnName("writerdeath");
            entity.Property(e => e.Writername)
                .HasMaxLength(150)
                .HasColumnName("writername");
        });

        modelBuilder.Entity<Hadithchapter>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("hadithchapter_pkey");

            entity.ToTable("hadithchapter");

            entity.HasIndex(e => new { e.Bookid, e.Chapternumber }, "hadithchapter_bookid_chapternumber_key").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Bookid).HasColumnName("bookid");
            entity.Property(e => e.Chapternumber).HasColumnName("chapternumber");
            entity.Property(e => e.Titlearabic)
                .HasMaxLength(300)
                .HasColumnName("titlearabic");
            entity.Property(e => e.Titleenglish)
                .HasMaxLength(300)
                .HasColumnName("titleenglish");
            entity.Property(e => e.Titleurdu)
                .HasMaxLength(300)
                .HasColumnName("titleurdu");

            entity.HasOne(d => d.Book).WithMany(p => p.Hadithchapters)
                .HasForeignKey(d => d.Bookid)
                .HasConstraintName("hadithchapter_bookid_fkey");
        });

        modelBuilder.Entity<Quranmetadatum>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("quranmetadata_pkey");

            entity.ToTable("quranmetadata");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Ayahid).HasColumnName("ayahid");
            entity.Property(e => e.Number).HasColumnName("number");
            entity.Property(e => e.Surahid).HasColumnName("surahid");
            entity.Property(e => e.Type)
                .HasMaxLength(30)
                .HasColumnName("type");

            entity.HasOne(d => d.Ayah).WithMany(p => p.Quranmetadata)
                .HasForeignKey(d => d.Ayahid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("quranmetadata_ayahid_fkey");

            entity.HasOne(d => d.Surah).WithMany(p => p.Quranmetadata)
                .HasForeignKey(d => d.Surahid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("quranmetadata_surahid_fkey");
        });

        modelBuilder.Entity<Surah>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("surah_pkey");

            entity.ToTable("surah");

            entity.HasIndex(e => e.Number, "surah_number_key").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Namearabic)
                .HasMaxLength(100)
                .HasColumnName("namearabic");
            entity.Property(e => e.Nameenglish)
                .HasMaxLength(200)
                .HasColumnName("nameenglish");
            entity.Property(e => e.Nametransliteration)
                .HasMaxLength(200)
                .HasColumnName("nametransliteration");
            entity.Property(e => e.Number).HasColumnName("number");
            entity.Property(e => e.Revelationorder).HasColumnName("revelationorder");
            entity.Property(e => e.Revelationtype)
                .HasMaxLength(50)
                .HasColumnName("revelationtype");
            entity.Property(e => e.Rukus).HasColumnName("rukus");
            entity.Property(e => e.Startindex).HasColumnName("startindex");
            entity.Property(e => e.Totalayahs).HasColumnName("totalayahs");
        });

        modelBuilder.Entity<Tafsir>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("tafsir_pkey");

            entity.ToTable("tafsir");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Ayahid).HasColumnName("ayahid");
            entity.Property(e => e.Language)
                .HasMaxLength(10)
                .HasColumnName("language");
            entity.Property(e => e.Scholar)
                .HasMaxLength(150)
                .HasColumnName("scholar");
            entity.Property(e => e.Text).HasColumnName("text");

            entity.HasOne(d => d.Ayah).WithMany(p => p.Tafsirs)
                .HasForeignKey(d => d.Ayahid)
                .HasConstraintName("tafsir_ayahid_fkey");
        });

        modelBuilder.Entity<Translation>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("translation_pkey");

            entity.ToTable("translation");

            entity.HasIndex(e => new { e.Ayahid, e.Language }, "translation_ayahid_language_key").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Ayahid).HasColumnName("ayahid");
            entity.Property(e => e.Language)
                .HasMaxLength(10)
                .HasColumnName("language");
            entity.Property(e => e.Text).HasColumnName("text");
            entity.Property(e => e.Translator)
                .HasMaxLength(150)
                .HasColumnName("translator");

            entity.HasOne(d => d.Ayah).WithMany(p => p.Translations)
                .HasForeignKey(d => d.Ayahid)
                .HasConstraintName("translation_ayahid_fkey");
        });

        // ── App feature tables ──
        modelBuilder.Entity<ChatSession>(e =>
        {
            e.HasIndex(s => s.UserId);
            e.Property(s => s.Title).HasMaxLength(200);
        });

        modelBuilder.Entity<ChatMessage>(e =>
        {
            e.HasIndex(m => new { m.SessionId, m.Sequence }).IsUnique();
        });

        modelBuilder.Entity<SessionContextCache>(e =>
        {
            e.HasKey(c => c.SessionId);
        });

        modelBuilder.Entity<Bookmark>(e =>
        {
            e.HasIndex(b => new { b.UserId, b.ContentType, b.SourceId }).IsUnique();
        });

        modelBuilder.Entity<Favorite>(e =>
        {
            e.HasIndex(f => new { f.UserId, f.ContentType, f.SourceId }).IsUnique();
        });

        modelBuilder.Entity<ReadingProgress>(e =>
        {
            e.HasIndex(r => new { r.UserId, r.SurahNumber, r.AyahNumber }).IsUnique();
        });

        modelBuilder.Entity<Feedback>(e =>
        {
            e.HasIndex(f => new { f.UserId, f.FeedbackType });
        });

        modelBuilder.Entity<Plan>(e =>
        {
            e.Property(p => p.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<Subscription>(e =>
        {
            e.HasIndex(s => s.UserId).IsUnique();
        });

        modelBuilder.Entity<CreditTransaction>(e =>
        {
            e.HasIndex(t => new { t.UserId, t.CreatedAt });
            e.HasIndex(t => t.ReferenceId).IsUnique();
        });

        modelBuilder.Entity<ReferralCode>(e =>
        {
            e.HasIndex(r => r.Code).IsUnique();
        });

        modelBuilder.Entity<ReferralRedemption>(e =>
        {
            e.HasIndex(r => new { r.ReferralCodeId, r.RedeemedByUserId }).IsUnique();
        });

        modelBuilder.Entity<AuditLog>(e =>
        {
            e.HasIndex(a => new { a.Action, a.CreatedAt });
        });

        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.HasIndex(t => t.UserId);
            e.HasIndex(t => t.TokenHash).IsUnique();
            e.HasIndex(t => t.FamilyId);
        });

        modelBuilder.Entity<PromoCampaign>(e =>
        {
            e.HasIndex(c => new { c.IsActive, c.StartsAtUtc, c.EndsAtUtc });
            e.Property(c => c.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<PromoRedemption>(e =>
        {
            e.HasIndex(r => new { r.CampaignId, r.UserId }).IsUnique();
        });

        modelBuilder.Entity<UserPreferences>(e =>
        {
            e.HasIndex(p => p.UserId).IsUnique();
            e.Property(p => p.LanguagesJson).HasMaxLength(500);
            e.Property(p => p.InterestsJson).HasMaxLength(500);
        });

        modelBuilder.Entity<SitePage>(e =>
        {
            e.HasIndex(p => p.Key).IsUnique();
            e.Property(p => p.Key).HasMaxLength(50);
            e.Property(p => p.Title).HasMaxLength(100);
            e.Property(p => p.Route).HasMaxLength(100);
        });

        modelBuilder.Entity<PageSection>(e =>
        {
            e.HasIndex(s => new { s.SitePageId, s.SortOrder });
            e.Property(s => s.SitePageId).HasMaxLength(50);
            e.Property(s => s.Title).HasMaxLength(200);
            e.Property(s => s.Config).HasMaxLength(2000);
        });

        modelBuilder.Entity<PageSectionLocalization>(e =>
        {
            e.HasIndex(l => new { l.PageSectionId, l.Language }).IsUnique();
            e.Property(l => l.PageSectionId).HasMaxLength(50);
            e.Property(l => l.Language).HasMaxLength(10);
            e.Property(l => l.Title).HasMaxLength(500);
            e.Property(l => l.Subtitle).HasMaxLength(1000);
            e.Property(l => l.ButtonText).HasMaxLength(200);
            e.Property(l => l.ButtonUrl).HasMaxLength(500);
            e.Property(l => l.ImageUrl).HasMaxLength(1000);
        });

        modelBuilder.Entity<PageSeo>(e =>
        {
            e.HasIndex(s => new { s.PageKey, s.Language }).IsUnique();
            e.Property(s => s.PageKey).HasMaxLength(50);
            e.Property(s => s.Language).HasMaxLength(10);
            e.Property(s => s.Title).HasMaxLength(200);
            e.Property(s => s.MetaDescription).HasMaxLength(500);
            e.Property(s => s.Canonical).HasMaxLength(500);
            e.Property(s => s.Robots).HasMaxLength(50);
            e.Property(s => s.OgTitle).HasMaxLength(200);
            e.Property(s => s.OgDescription).HasMaxLength(500);
            e.Property(s => s.OgImage).HasMaxLength(1000);
        });

        modelBuilder.Entity<RolePermission>(e =>
        {
            e.HasIndex(r => new { r.RoleName, r.Permission }).IsUnique();
            e.Property(r => r.RoleName).HasMaxLength(50);
            e.Property(r => r.Permission).HasMaxLength(50);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
