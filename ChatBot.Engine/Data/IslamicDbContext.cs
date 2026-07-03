using System;
using System.Collections.Generic;
using ChatBot.Engine.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace ChatBot.Engine.Data;

public partial class IslamicDbContext : DbContext
{
    public IslamicDbContext()
    {
    }

    public IslamicDbContext(DbContextOptions<IslamicDbContext> options)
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

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=IslamicChatBot;Username=bidengine;Password=yourpassword", x => x.UseVector());

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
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
                .HasMaxLength(4096)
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

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
