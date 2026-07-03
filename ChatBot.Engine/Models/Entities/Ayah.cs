using System;
using System.Collections.Generic;

namespace ChatBot.Engine.Models.Entities;

public partial class Ayah
{
    public long Id { get; set; }

    public int Surahid { get; set; }

    public int Ayahnumber { get; set; }

    public string Textarabic { get; set; } = null!;

    public int Juznumber { get; set; }

    public int Hizbquarter { get; set; }

    public int Manzil { get; set; }

    public int Rukunumber { get; set; }

    public bool Sajda { get; set; }

    public string? Sajdatype { get; set; }

    public virtual ICollection<Quranmetadatum> Quranmetadata { get; set; } = new List<Quranmetadatum>();

    public virtual Surah Surah { get; set; } = null!;

    public virtual ICollection<Tafsir> Tafsirs { get; set; } = new List<Tafsir>();

    public virtual ICollection<Translation> Translations { get; set; } = new List<Translation>();
}
